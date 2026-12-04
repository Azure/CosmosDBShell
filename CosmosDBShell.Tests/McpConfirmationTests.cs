// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation.  All rights reserved.
// ------------------------------------------------------------

namespace CosmosShell.Tests;

using System.Net;
using System.Text.Json;
using Azure.Data.Cosmos.Shell.Core;
using Azure.Data.Cosmos.Shell.Mcp;
using Azure.Data.Cosmos.Shell.States;
using Azure.Data.Cosmos.Shell.Util;
using CosmosShell.Tests.CommandTests;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using NSubstitute;

[Collection(CosmosShell.Tests.Shell.ThemeStateTestCollection.Name)]
public class McpConfirmationTests
{
    [Theory]
    [InlineData("mkcon")]
    [InlineData("create")]
    public async Task ContainerCreation_OverMcp_BindsUniqueKeyPolicy(string toolName)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(10));
        using var host = McpServer.CreateHost(new Program.CosmosShellOptions { McpPort = 0 });
        await host.StartAsync(timeout.Token);
        var shell = ShellInterpreter.Instance;
        var originalState = shell.State;
        using var cosmos = Substitute.For<CosmosClient>();
        try
        {
            cosmos.Endpoint.Returns(new Uri("https://example.documents.azure.com"));
            var database = Substitute.For<Database>();
            cosmos.GetDatabase("db").Returns(database);
            var databaseResponse = Substitute.For<DatabaseResponse>();
            databaseResponse.StatusCode.Returns(HttpStatusCode.OK);
            database.ReadAsync(Arg.Any<RequestOptions>(), Arg.Any<CancellationToken>()).Returns(databaseResponse);
            var created = Substitute.For<ContainerResponse>();
            created.StatusCode.Returns(HttpStatusCode.Created);
            created.Container.Id.Returns("Items");
            ContainerProperties? sent = null;
            database.CreateContainerIfNotExistsAsync(
                Arg.Do<ContainerProperties>(properties => sent = properties),
                Arg.Any<ThroughputProperties>(), Arg.Any<RequestOptions>(), Arg.Any<CancellationToken>()).Returns(created);
            shell.State = new DatabaseState("db", cosmos);

            var address = host.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single();
            var transport = new HttpClientTransport(new HttpClientTransportOptions { Endpoint = new Uri(address.TrimEnd('/') + "/") });
            await using var client = await McpClient.CreateAsync(transport, cancellationToken: timeout.Token);
            var args = new Dictionary<string, object?>
            {
                ["name"] = "Items",
                ["partition_key"] = "/tenant",
                ["unique_key_policy"] = """{"uniqueKeys":[{"paths":["/sku"]},{"paths":["/supplier","/externalCode"]}]}""",
            };
            if (toolName == "create")
            {
                args["item"] = "container";
            }

            var result = await client.CallToolAsync(toolName, args, cancellationToken: timeout.Token);

            Assert.False(result.IsError);
            Assert.NotNull(sent);
            Assert.Collection(
                sent.UniqueKeyPolicy.UniqueKeys,
                key => Assert.Equal(["/sku"], key.Paths),
                key => Assert.Equal(["/supplier", "/externalCode"], key.Paths));
        }
        finally
        {
            shell.State = originalState;
            await host.StopAsync(TestContext.Current.CancellationToken);
        }
    }

    [Theory]
    [InlineData("rmcon", "accept", null)]
    [InlineData("rmdb", "accept", null)]
    [InlineData("rmcon", "accept", "2025-11-25")]
    [InlineData("rmdb", "accept", "2025-11-25")]
    [InlineData("rmcon", "decline", null)]
    [InlineData("rmdb", "decline", null)]
    [InlineData("rmcon", null, null)]
    [InlineData("rmdb", null, null)]
    public async Task ResourceDeletion_OverHttp_RequiresOnlyMcpApproval(string commandName, string? action, string? requestedVersion)
    {
        const string databaseName = "ExampleShop";
        const string containerName = "ScratchProducts";
        var cosmos = Substitute.For<CosmosClient>();
        cosmos.Endpoint.Returns(new Uri("https://example.invalid"));
        var database = Substitute.For<Database>();
        var container = Substitute.For<Container>();
        cosmos.GetDatabase(databaseName).Returns(database);
        cosmos.GetDatabaseQueryIterator<DatabaseProperties>()
            .Returns(_ => ScriptMocks.SinglePage<DatabaseProperties>([new DatabaseProperties { Id = databaseName }]));
        var databaseRead = Substitute.For<DatabaseResponse>();
        databaseRead.StatusCode.Returns(HttpStatusCode.OK);
        database.ReadAsync(cancellationToken: Arg.Any<CancellationToken>()).Returns(databaseRead);
        database.GetContainer(containerName).Returns(container);
        database.GetContainerQueryIterator<ContainerProperties>()
            .Returns(_ => ScriptMocks.SinglePage<ContainerProperties>([new ContainerProperties(containerName, "/id")]));
        database.DeleteAsync(cancellationToken: Arg.Any<CancellationToken>()).Returns(Substitute.For<DatabaseResponse>());
        container.DeleteContainerAsync(cancellationToken: Arg.Any<CancellationToken>()).Returns(Substitute.For<ContainerResponse>());

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(10));
        using var host = McpServer.CreateHost(new Program.CosmosShellOptions { McpPort = 0 });
        await host.StartAsync(timeout.Token);
        var shell = ShellInterpreter.Instance;
        var originalState = shell.State;
        try
        {
            shell.State = new ConnectedState(cosmos);
            var prompts = new List<string?>();
            var address = host.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single();
            var transport = new HttpClientTransport(new HttpClientTransportOptions { Endpoint = new Uri(address.TrimEnd('/') + "/") });
            await using var client = await McpClient.CreateAsync(
                transport,
                new McpClientOptions
                {
                    ProtocolVersion = requestedVersion,
                    Handlers = new McpClientHandlers
                    {
                        ElicitationHandler = action is null ? null : (request, _) =>
                        {
                            prompts.Add(request?.Message);
                            return ValueTask.FromResult(new ElicitResult { Action = action });
                        },
                    },
                },
                cancellationToken: timeout.Token);

            var isContainer = commandName == "rmcon";
            var target = isContainer ? containerName : databaseName;
            var arguments = new Dictionary<string, object?> { ["name"] = target };
            if (isContainer)
            {
                arguments["database"] = databaseName;
            }

            var approved = action == "accept";
            if (!approved)
            {
                arguments["force"] = true;
            }

            // The test host has no interactive console; accepted calls omit force.
            var result = await client.CallToolAsync(commandName, arguments, cancellationToken: timeout.Token);

            if (action is null)
            {
                Assert.Empty(prompts);
            }
            else
            {
                var prompt = Assert.Single(prompts);
                Assert.Contains(target, prompt);
                Assert.Contains(databaseName, prompt);
                Assert.Contains("example.invalid", prompt);
            }

            Assert.Equal(!approved, result.IsError == true);
            using var document = JsonDocument.Parse(Assert.IsType<TextContentBlock>(Assert.Single(result.Content)).Text);
            if (approved)
            {
                var payload = document.RootElement.GetProperty("result");
                Assert.True(payload.GetProperty("deleted").GetBoolean());
                Assert.False(payload.GetProperty("dryRun").GetBoolean());
                Assert.Equal(target, payload.GetProperty("id").GetString());
                Assert.Equal(isContainer ? "container" : "database", payload.GetProperty("type").GetString());
            }
            else
            {
                Assert.False(document.RootElement.TryGetProperty("result", out _));
            }

            await database.Received(approved && !isContainer ? 1 : 0).DeleteAsync(cancellationToken: Arg.Any<CancellationToken>());
            await container.Received(approved && isContainer ? 1 : 0).DeleteContainerAsync(cancellationToken: Arg.Any<CancellationToken>());
        }
        finally
        {
            await host.StopAsync(TestContext.Current.CancellationToken);
                shell.State = originalState;
        }
    }

    [Theory]
    [InlineData("import", "accept", null)]
    [InlineData("export", "accept", null)]
    [InlineData("import", "decline", null)]
    [InlineData("export", "decline", null)]
    [InlineData("import", "accept", "2025-11-25")]
    [InlineData("export", "accept", "2025-11-25")]
    [InlineData("import", "decline", "2025-11-25")]
    [InlineData("export", "decline", "2025-11-25")]
    public async Task FileTransfer_OverHttp_RequiresApproval(string commandName, string action, string? requestedVersion)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(10));
        using var host = McpServer.CreateHost(new Program.CosmosShellOptions { McpPort = 0 });
        await host.StartAsync(timeout.Token);
        var directory = Path.Join(Path.GetTempPath(), $"mcp-local-read-{Guid.NewGuid():N}");
        var file = Path.Join(directory, "sample.json");
        var shell = Azure.Data.Cosmos.Shell.Core.ShellInterpreter.Instance;
        var originalState = shell.State;
        try
        {
            shell.State = new Azure.Data.Cosmos.Shell.States.DisconnectedState();
            Directory.CreateDirectory(directory);
            const string content = "[{\"id\":\"approved-local-content\"}]";
            await File.WriteAllTextAsync(file, content, timeout.Token);
            var prompts = new List<string?>();
            var address = host.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single();
            var transport = new HttpClientTransport(new HttpClientTransportOptions { Endpoint = new Uri(address.TrimEnd('/') + "/") });
            await using var client = await McpClient.CreateAsync(
                transport,
                new McpClientOptions
                {
                    ProtocolVersion = requestedVersion,
                    Handlers = new McpClientHandlers
                    {
                        ElicitationHandler = (request, _) =>
                        {
                            prompts.Add(request?.Message);
                            return ValueTask.FromResult(new ElicitResult { Action = action });
                        },
                    },
                },
                cancellationToken: timeout.Token);
            var arguments = commandName == "import"
                ? new Dictionary<string, object?> { ["file"] = file, ["dry-run"] = true }
                : new Dictionary<string, object?> { ["file"] = file, ["force"] = true };
            var result = await client.CallToolAsync(commandName, arguments, cancellationToken: timeout.Token);

            var prompt = Assert.Single(prompts);
            Assert.Contains("Confirm local filesystem access", prompt);
            Assert.Contains(ShellLiteral.Quote(file), prompt);
            Assert.Contains(Directory.GetCurrentDirectory(), prompt);
            Assert.Contains("Account:", prompt);
            Assert.Contains("Current location:", prompt);
            Assert.DoesNotContain("destructive", prompt);
            Assert.Equal(action != "accept" || commandName == "export", result.IsError == true);
            using var document = JsonDocument.Parse(Assert.IsType<TextContentBlock>(Assert.Single(result.Content)).Text);
            if (action == "accept")
            {
                if (commandName == "import")
                {
                    Assert.Equal(1, document.RootElement.GetProperty("result").GetProperty("validated").GetInt32());
                }
                else
                {
                    Assert.Contains("not connected", document.RootElement.GetProperty("error").GetString(), StringComparison.OrdinalIgnoreCase);
                }
            }
            else
            {
                Assert.Contains("was not approved", document.RootElement.GetProperty("error").GetString());
                Assert.False(document.RootElement.TryGetProperty("result", out _));
            }

            Assert.Equal(content, await File.ReadAllTextAsync(file, timeout.Token));
        }
        finally
        {
            await host.StopAsync(TestContext.Current.CancellationToken);
            shell.State = originalState;
            File.Delete(file);
            Directory.Delete(directory);
        }
    }

    [Theory]
    [InlineData("cat", null)]
    [InlineData("dir", null)]
    [InlineData("jq", null)]
    [InlineData("cat", "2025-11-25")]
    [InlineData("dir", "2025-11-25")]
    [InlineData("jq", "2025-11-25")]
    public async Task RestrictedFilesystemCommand_OverHttp_RefusesEvenWithConfirmationSupport(string commandName, string? requestedVersion)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(10));
        using var host = McpServer.CreateHost(new Program.CosmosShellOptions { McpPort = 0 });
        await host.StartAsync(timeout.Token);
        try
        {
            var prompts = 0;
            var address = host.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single();
            var transport = new HttpClientTransport(new HttpClientTransportOptions { Endpoint = new Uri(address.TrimEnd('/') + "/") });
            await using var client = await McpClient.CreateAsync(
                transport,
                new McpClientOptions
                {
                    ProtocolVersion = requestedVersion,
                    Handlers = new McpClientHandlers
                    {
                        ElicitationHandler = (_, _) =>
                        {
                            prompts++;
                            return ValueTask.FromResult(new ElicitResult { Action = "accept" });
                        },
                    },
                },
                cancellationToken: timeout.Token);
            var result = await client.CallToolAsync(commandName, cancellationToken: timeout.Token);

            Assert.True(result.IsError);
            Assert.Equal(0, prompts);
            using var document = JsonDocument.Parse(Assert.IsType<TextContentBlock>(Assert.Single(result.Content)).Text);
            Assert.Contains($"Command '{commandName}' is restricted for MCP", document.RootElement.GetProperty("error").GetString());
        }
        finally
        {
            await host.StopAsync(TestContext.Current.CancellationToken);
        }
    }

    [Theory]
    [InlineData("run", false, 1, "was not approved")]
    [InlineData("run", true, 0, "not connected")]
    [InlineData("delete", true, 0, "not connected")]
    [InlineData("begin", false, 0, "MCP supports only the stateless 'bulk run'")]
    [InlineData("execute", false, 0, "MCP supports only the stateless 'bulk run'")]
    public async Task Bulk_McpRequiresConfirmationExceptDryRunAndRejectsStatefulSubcommands(string subcommand, bool dryRun, int expectedPrompts, string expectedText)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(10));
        using var host = McpServer.CreateHost(new Program.CosmosShellOptions { McpPort = 0 });
        await host.StartAsync(timeout.Token);
        try
        {
            var prompts = 0;
            var address = host.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single();
            var transport = new HttpClientTransport(new HttpClientTransportOptions { Endpoint = new Uri(address.TrimEnd('/') + "/") });
            await using var client = await McpClient.CreateAsync(
                transport,
                new McpClientOptions
                {
                    Handlers = new McpClientHandlers
                    {
                        ElicitationHandler = (_, _) =>
                        {
                            prompts++;
                            return ValueTask.FromResult(new ElicitResult { Action = "decline" });
                        },
                    },
                },
                cancellationToken: timeout.Token);
            var arguments = new Dictionary<string, object?> { ["subcommand"] = subcommand, ["yes"] = true };
            if (subcommand == "run")
            {
                arguments["data"] = "[{\"op\":\"delete\",\"id\":\"1\",\"partitionKey\":\"a\"}]";
            }

            if (subcommand == "delete")
            {
                arguments["where"] = "true";
            }

            if (dryRun)
            {
                arguments["dry-run"] = true;
            }

            var result = await client.CallToolAsync("bulk", arguments, cancellationToken: timeout.Token);
            Assert.Equal(expectedPrompts, prompts);
            Assert.True(result.IsError);
            var text = Assert.IsType<TextContentBlock>(Assert.Single(result.Content)).Text;
            using var document = JsonDocument.Parse(text);
            Assert.Contains(expectedText, document.RootElement.GetProperty("error").GetString(), StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            await host.StopAsync(TestContext.Current.CancellationToken);
        }
    }

    [Theory]
    [InlineData("delete")]
    [InlineData("patch")]
    public async Task Bulk_DryRunSaveRequiresConfirmationAndDeclineCreatesNoFile(string subcommand)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(10));
        using var host = McpServer.CreateHost(new Program.CosmosShellOptions { McpPort = 0 });
        await host.StartAsync(timeout.Token);
        var path = Path.Join(Path.GetTempPath(), $"bulk-confirm-{Guid.NewGuid():N}.jsonl");
        try
        {
            var prompts = 0;
            var address = host.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single();
            var transport = new HttpClientTransport(new HttpClientTransportOptions { Endpoint = new Uri(address.TrimEnd('/') + "/") });
            await using var client = await McpClient.CreateAsync(
                transport,
                new McpClientOptions
                {
                    Handlers = new McpClientHandlers
                    {
                        ElicitationHandler = (_, _) =>
                        {
                            prompts++;
                            return ValueTask.FromResult(new ElicitResult { Action = "decline" });
                        },
                    },
                },
                cancellationToken: timeout.Token);
            var arguments = new Dictionary<string, object?>
            {
                ["subcommand"] = subcommand,
                ["where"] = "true",
                ["dry-run"] = true,
                ["save"] = path,
                ["yes"] = true,
            };
            if (subcommand == "patch")
            {
                arguments["operations"] = "[{\"op\":\"remove\",\"path\":\"/old\"}]";
            }

            var result = await client.CallToolAsync("bulk", arguments, cancellationToken: timeout.Token);
            Assert.Equal(1, prompts);
            Assert.True(result.IsError);
            Assert.False(File.Exists(path));
            using var document = JsonDocument.Parse(Assert.IsType<TextContentBlock>(Assert.Single(result.Content)).Text);
            Assert.Contains("was not approved", document.RootElement.GetProperty("error").GetString());
        }
        finally
        {
            await host.StopAsync(TestContext.Current.CancellationToken);
            File.Delete(path);
        }
    }

    [Theory]
    [InlineData(null, "2026-07-28")] // Stateless request; confirmation uses native multi-round-trip requests.
    [InlineData("2025-11-25", "2025-11-25")] // Initialize handshake; confirmation is sent over the session.
    public async Task DestructiveCommand_OverHttp_AsksClientAndHonorsDecline(string? requestedVersion, string negotiatedVersion)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(10));
        using var host = McpServer.CreateHost(new Program.CosmosShellOptions { McpPort = 0 });
        await host.StartAsync(timeout.Token);
        try
        {
            var prompts = new List<string?>();
            var address = host.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single();
            var transport = new HttpClientTransport(new HttpClientTransportOptions
            {
                Endpoint = new Uri(address.TrimEnd('/') + "/"),
            });
            await using var client = await McpClient.CreateAsync(
                transport,
                new McpClientOptions
                {
                    ProtocolVersion = requestedVersion,
                    Handlers = new McpClientHandlers
                    {
                        ElicitationHandler = (request, _) =>
                        {
                            prompts.Add(request?.Message);
                            return ValueTask.FromResult(new ElicitResult { Action = "decline" });
                        },
                    },
                },
                cancellationToken: timeout.Token);
            Assert.Equal(negotiatedVersion, client.NegotiatedProtocolVersion);

            var result = await client.CallToolAsync(
                "rmdb",
                new Dictionary<string, object?> { ["name"] = "McpConfirmationTestDb" },
                cancellationToken: timeout.Token);

            var prompt = Assert.Single(prompts);
            Assert.Contains("rmdb \"McpConfirmationTestDb\"", prompt);
            Assert.True(result.IsError);
            using var document = JsonDocument.Parse(Assert.IsType<TextContentBlock>(Assert.Single(result.Content)).Text);
            Assert.Contains("was not approved by the user", document.RootElement.GetProperty("error").GetString());
        }
        finally
        {
            await host.StopAsync(TestContext.Current.CancellationToken);
        }
    }
}
