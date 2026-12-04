// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation.  All rights reserved.
// ------------------------------------------------------------

namespace CosmosShell.Tests;

using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

using Azure.Data.Cosmos.Shell.Core;
using Azure.Data.Cosmos.Shell.Commands;
using Azure.Data.Cosmos.Shell.Mcp;
using Azure.Data.Cosmos.Shell.Parser;
using Azure.Data.Cosmos.Shell.States;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging;
using Microsoft.Azure.Cosmos;

using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

using NSubstitute;

using Spectre.Console;

// Exercises ToolOperations.CallToolHandler / ListToolsHandler against the shared
// ShellInterpreter.Instance singleton. Placed in the theme-state collection so the
// success path (which writes the highlighted command line through AnsiConsole) does
// not race with other tests that swap the global console or theme.
[Collection(CosmosShell.Tests.Shell.ThemeStateTestCollection.Name)]
public class ToolOperationsCallToolTests : IDisposable
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ExecuteTool_ReportedServiceFailure_LogsDebugWithFullExceptionOnlyWhenVerbose(bool verbose)
    {
        var shell = ShellInterpreter.Instance;
        var originalOptions = shell.Options;
        var logger = new RecordingLogger();
        var tool = new ToolOperations(logger, this.locationSubscriptions);
        try
        {
            shell.Options = new Program.CosmosShellOptions { Verbose = verbose };
            var result = await tool.ExecuteToolAsync(
                shell.App.Commands["mkcon"],
                new Shell.ExecuteCommandExceptionTests.ServiceErrorTestCommand(),
                "mkcon test /id", null,
                TestContext.Current.CancellationToken);

            var (isError, root, document) = ReadResult(result);
            using (document)
            {
                Assert.True(isError);
                Assert.Equal(
                    $"Error executing command 'mkcon': {Shell.CommandExceptionServiceErrorTests.ThroughputMessage}",
                    root.GetProperty("error").GetString());
            }

            Assert.DoesNotContain(logger.Entries, entry => entry.Level == LogLevel.Error);
            var log = Assert.Single(logger.Entries, entry => entry.Level == LogLevel.Debug);
            if (verbose)
            {
                var exception = Assert.IsAssignableFrom<Exception>(log.Exception);
                Assert.Contains("/internal/replicas", exception.ToString());
            }
            else
            {
                Assert.Null(log.Exception);
                Assert.DoesNotContain("ActivityId", log.Message);
                Assert.Contains(Shell.CommandExceptionServiceErrorTests.ThroughputMessage, log.Message);
            }
        }
        finally
        {
            shell.Options = originalOptions;
        }
    }

    private sealed class RecordingLogger : ILogger<ToolOperations>
    {
        public List<(LogLevel Level, string Message, Exception? Exception)> Entries { get; } = new();

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            this.Entries.Add((logLevel, formatter(state, exception), exception));
        }
    }

    private readonly LocationResourceSubscriptions locationSubscriptions =
        new(NullLogger<LocationResourceSubscriptions>.Instance);

    public void Dispose()
    {
        this.locationSubscriptions.Dispose();
    }

    private ToolOperations CreateToolOperations()
    {
        return new ToolOperations(NullLogger<ToolOperations>.Instance, this.locationSubscriptions);
    }

    private static RequestContext<CallToolRequestParams> CallContext(string? name, Dictionary<string, JsonElement>? arguments = null)
    {
        var context = (RequestContext<CallToolRequestParams>)RuntimeHelpers.GetUninitializedObject(
            typeof(RequestContext<CallToolRequestParams>));
        if (name != null)
        {
            context.Params = new CallToolRequestParams { Name = name, Arguments = arguments };
        }

        return context;
    }

    private static RequestContext<ListToolsRequestParams> ListContext()
    {
        return (RequestContext<ListToolsRequestParams>)RuntimeHelpers.GetUninitializedObject(
            typeof(RequestContext<ListToolsRequestParams>));
    }

    private static JsonElement Json(string raw)
    {
        using var document = JsonDocument.Parse(raw);
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData("mkcon", false)]
    [InlineData("create", false)]
    [InlineData("mkcon", true)]
    [InlineData("create", true)]
    public async Task ContainerCreation_ForwardsFullTextPolicy(string command, bool useMcp)
    {
        const string policy = """{"defaultLanguage":"en-US","fullTextPaths":[{"path":"/description","language":"en-US"},{"path":"/notes/[]","language":"fr-FR"}]}""";
        var shell = ShellInterpreter.Instance;
        var originalState = shell.State;
        var client = Substitute.For<CosmosClient>();
        client.Endpoint.Returns(new Uri("https://example.invalid"));
        var db = Substitute.For<Database>();
        var dbResponse = Substitute.For<DatabaseResponse>();
        dbResponse.StatusCode.Returns(System.Net.HttpStatusCode.OK);
        db.ReadAsync(cancellationToken: Arg.Any<CancellationToken>()).Returns(dbResponse);
        client.GetDatabase("shop").Returns(db);
        var response = Substitute.For<ContainerResponse>();
        response.StatusCode.Returns(System.Net.HttpStatusCode.Created);
        response.Container.Id.Returns("products");
        ContainerProperties? sent = null;
        db.CreateContainerIfNotExistsAsync(Arg.Any<ContainerProperties>(), Arg.Any<ThroughputProperties>(), Arg.Any<RequestOptions>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                sent = call.Arg<ContainerProperties>();
                return response;
            });

        try
        {
            shell.State = new DatabaseState("shop", client);
            if (useMcp)
            {
                var tool = this.CreateToolOperations();
                var tools = await tool.ListToolsHandler(ListContext(), TestContext.Current.CancellationToken);
                var schema = Assert.Single(tools.Tools, entry => entry.Name == command).InputSchema;
                Assert.Equal("object", schema.GetProperty("properties").GetProperty("full-text-policy").GetProperty("type").GetString());
                var arguments = new Dictionary<string, JsonElement>
                {
                    ["name"] = Json("\"products\""),
                    ["partition_key"] = Json("\"/tenantId\""),
                    ["full-text-policy"] = Json(policy),
                };
                if (command == "create")
                {
                    arguments["item"] = Json("\"container\"");
                }

                var result = await tool.CallToolHandler(CallContext(command, arguments), TestContext.Current.CancellationToken);
                Assert.False(result.IsError == true, Assert.IsType<TextContentBlock>(Assert.Single(result.Content)).Text);
            }
            else
            {
                var verb = command == "create" ? "create container" : "mkcon";
                var result = await shell.ExecuteCommandAsync($"{verb} products /tenantId --full-text-policy='{policy}'", TestContext.Current.CancellationToken);
                Assert.False(result.IsError, result.GenerateOutputText());
            }

            var actual = Assert.IsType<FullTextPolicy>(sent?.FullTextPolicy);
            Assert.Equal("en-US", actual.DefaultLanguage);
            Assert.Collection(
                actual.FullTextPaths,
                first => Assert.Equal(("/description", "en-US"), (first.Path, first.Language)),
                second => Assert.Equal(("/notes/[]", "fr-FR"), (second.Path, second.Language)));
        }
        finally
        {
            shell.State = originalState;
        }
    }

    [Theory]
    [InlineData("null")]
    [InlineData("\"{}\"")]
    [InlineData("[]")]
    public async Task ContainerCreation_McpRequiresAnObject(string policy)
    {
        var arguments = new Dictionary<string, JsonElement>
        {
            ["name"] = Json("\"products\""),
            ["partition_key"] = Json("\"/tenantId\""),
            ["full-text-policy"] = Json(policy),
        };
        var result = await this.CreateToolOperations().CallToolHandler(CallContext("mkcon", arguments), TestContext.Current.CancellationToken);
        var (isError, root, document) = ReadResult(result);
        using (document)
        {
            Assert.True(isError);
            Assert.Contains("Expected a JSON object", root.GetProperty("error").GetString());
        }
    }

    private static (bool IsError, JsonElement Root, JsonDocument Document) ReadResult(CallToolResult result)
    {
        var text = Assert.IsType<TextContentBlock>(Assert.Single(result.Content)).Text;
        var document = JsonDocument.Parse(text);
        return (result.IsError == true, document.RootElement, document);
    }

    [Fact]
    public async Task CallTool_NullParams_ReturnsError()
    {
        var tool = CreateToolOperations();

        var result = await tool.CallToolHandler(CallContext(null), CancellationToken.None);

        var (isError, root, document) = ReadResult(result);
        using (document)
        {
            Assert.True(isError);
            Assert.Contains("null parameters", root.GetProperty("error").GetString());
        }
    }

    [Fact]
    public async Task CallTool_UnknownCommand_ReturnsError()
    {
        var tool = CreateToolOperations();

        var result = await tool.CallToolHandler(CallContext("definitely-not-a-command"), CancellationToken.None);

        var (isError, root, document) = ReadResult(result);
        using (document)
        {
            Assert.True(isError);
            Assert.Contains("Could not find command", root.GetProperty("error").GetString());
        }
    }

    [Fact]
    public async Task CallTool_RestrictedCommand_ReturnsError()
    {
        var tool = CreateToolOperations();
        Assert.True(ShellInterpreter.Instance.App.Commands["exit"].McpRestricted);

        var result = await tool.CallToolHandler(CallContext("exit"), CancellationToken.None);

        var (isError, root, document) = ReadResult(result);
        using (document)
        {
            Assert.True(isError);
            Assert.Contains("restricted for MCP", root.GetProperty("error").GetString());
        }
    }

    [Fact]
    public async Task ConfirmDestructive_NoElicitationSupport_RefusesAndDoesNotExecute()
    {
        var tool = CreateToolOperations();

        var result = await tool.ConfirmCommandAsync(
            null,
            "rmdb",
            "rmdb mydb",
            CancellationToken.None);

        Assert.NotNull(result);
        var (isError, root, document) = ReadResult(result!);
        using (document)
        {
            Assert.True(isError);
            var error = root.GetProperty("error").GetString();
            Assert.Contains("does not support confirmation prompts", error);
            Assert.Contains("rmdb mydb", error);
        }
    }

    [Theory]
    [InlineData("dir", "{}")]
    [InlineData("dir", "{\"filter\":\"*.json\"}")]
    [InlineData("dir", "{\"directory\":\"missing-directory\",\"recursive\":true,\"list\":true}")]
    [InlineData("dir", "{\"d\":\"missing-directory\",\"r\":true,\"l\":true}")]
    [InlineData("cat", "{\"path\":\"missing-file.json\"}")]
    [InlineData("jq", "{\"args\":[\"-n\",\"--rawfile\",\"text\",\"missing-file.json\",\"$text\"]}")]
    public async Task CallTool_RestrictedFilesystemCommands_RefuseBeforeAccess(string commandName, string argumentsJson)
    {
        var history = ShellInterpreter.Instance.History.ToArray();
        var arguments = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(argumentsJson);
        var result = await CreateToolOperations().CallToolHandler(
            CallContext(commandName, arguments), TestContext.Current.CancellationToken);

        var (isError, root, document) = ReadResult(result);
        using (document)
        {
            Assert.True(isError);
            Assert.Contains($"Command '{commandName}' is restricted for MCP", root.GetProperty("error").GetString());
            Assert.DoesNotContain("needs your confirmation", root.GetProperty("error").GetString());
        }

        Assert.Equal(history, ShellInterpreter.Instance.History);
    }

    [Theory]
    [InlineData("import", "{\"file\":\"missing-file.json\"}")]
    [InlineData("import", "{\"file\":\"missing-file.json\",\"dry-run\":true}")]
    [InlineData("export", "{\"file\":\"missing-file.json\"}")]
    [InlineData("export", "{\"file\":\"missing-file.json\",\"force\":true}")]
    public async Task CallTool_FileTransfersWithoutConfirmation_RefuseBeforeAccess(string commandName, string argumentsJson)
    {
        var history = ShellInterpreter.Instance.History.ToArray();
        var arguments = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(argumentsJson);

        var result = await CreateToolOperations().CallToolHandler(
            CallContext(commandName, arguments), TestContext.Current.CancellationToken);

        var (isError, root, document) = ReadResult(result);
        using (document)
        {
            Assert.True(isError);
            Assert.Contains("accesses the local filesystem", root.GetProperty("error").GetString());
            Assert.Contains("does not support confirmation prompts", root.GetProperty("error").GetString());
            Assert.DoesNotContain("is destructive", root.GetProperty("error").GetString());
        }

        Assert.Equal(history, ShellInterpreter.Instance.History);
    }

    [Theory]
    [InlineData("import", "accept")]
    [InlineData("export", "accept")]
    [InlineData("import", "decline")]
    [InlineData("export", "decline")]
    [InlineData("import", "cancel")]
    [InlineData("export", "cancel")]
    [InlineData("import", "throw")]
    [InlineData("export", "throw")]
    public async Task ExecuteTool_FileTransfers_OnlyExecuteAfterApproval(string commandName, string action)
    {
        var shell = ShellInterpreter.Instance;
        var command = new TrackingCommand();
        var commandLine = $"{commandName} \"sample.json\"";
        var history = shell.History.ToArray();
        var result = await CreateToolOperations().ExecuteToolAsync(
            shell.App.Commands[commandName], command, commandLine,
            (request, _, _, confirmationCommandLine) =>
            {
                Assert.Contains("Confirm local filesystem access", request.Message);
                Assert.Contains(commandLine, request.Message);
                Assert.Contains(Directory.GetCurrentDirectory(), request.Message);
                Assert.Contains("Account:", request.Message);
                Assert.Contains("Current location:", request.Message);
                Assert.Contains(commandName == "import" ? "upload its contents" : "overwrite an existing file", request.Message);
                Assert.DoesNotContain("permanently change or delete", request.Message);
                Assert.Equal(
                    new[] { commandLine, Directory.GetCurrentDirectory() },
                    JsonSerializer.Deserialize<string[]>(confirmationCommandLine));
                if (action == "throw")
                {
                    throw new InvalidOperationException("prompt failed");
                }

                return new ValueTask<ElicitResult>(new ElicitResult { Action = action });
            }, TestContext.Current.CancellationToken);

        var (isError, root, document) = ReadResult(result);
        using (document)
        {
            Assert.Equal(action != "accept", isError);
            Assert.Equal(action == "accept", command.Executed);
            if (action != "accept")
            {
                Assert.Equal(history, shell.History);
                Assert.False(root.TryGetProperty("result", out _));
            }
        }
    }

    [Theory]
    [InlineData("import", false)]
    [InlineData("export", false)]
    [InlineData("import", true)]
    [InlineData("export", true)]
    public async Task ExecuteTool_LocalFilesystemConfirmationRetry_BindsWorkingDirectory(string commandName, bool differentDirectory)
    {
        var shell = ShellInterpreter.Instance;
        var commandLine = $"{commandName} sample";
        var command = new TrackingCommand();
        var exception = await Assert.ThrowsAsync<InputRequiredException>(() => CreateToolOperations().ExecuteToolAsync(
            shell.App.Commands[commandName], command, commandLine,
            (request, stateVersion, _, confirmationCommandLine) => throw new InputRequiredException(
                inputRequests: new Dictionary<string, InputRequest> { ["confirm"] = InputRequest.ForElicitation(request) },
                requestState: ConfirmationRequestState.Create(
                    differentDirectory
                        ? JsonSerializer.Serialize(new[] { commandLine, Path.Join(Directory.GetCurrentDirectory(), "other") })
                        : confirmationCommandLine,
                    stateVersion)),
            TestContext.Current.CancellationToken));

        Assert.False(command.Executed);
        var retry = ConfirmationRetry("accept", exception.Result.RequestState!);
        var result = await CreateToolOperations().ExecuteToolAsync(
            shell.App.Commands[commandName], command, commandLine, null, TestContext.Current.CancellationToken, retry);

        Assert.Equal(differentDirectory, result.IsError == true);
        Assert.Equal(!differentDirectory, command.Executed);
        var replay = new TrackingCommand();
        var replayResult = await CreateToolOperations().ExecuteToolAsync(
            shell.App.Commands[commandName], replay, commandLine, null, TestContext.Current.CancellationToken, retry);
        Assert.True(replayResult.IsError);
        Assert.False(replay.Executed);
    }

    [Fact]
    public async Task CallTool_RmWithPartitionKeyAndETag_ConfirmationShowsTargetConditions()
    {
        var tool = CreateToolOperations();
        var arguments = new Dictionary<string, JsonElement>
        {
            ["pattern"] = Json("\"order-123\""),
            ["key"] = Json("\"id\""),
            ["pk"] = Json("\"customer-42\""),
            ["etag"] = Json("\"\\\"etag-1\\\"\""),
            ["database"] = Json("\"MyDb\""),
            ["container"] = Json("\"Orders\""),
        };

        var result = await tool.CallToolHandler(CallContext("rm", arguments), CancellationToken.None);

        var (isError, root, document) = ReadResult(result);
        using (document)
        {
            Assert.True(isError);
            var error = root.GetProperty("error").GetString();
            Assert.Contains("does not support confirmation prompts", error);
            Assert.Contains("rm \"order-123\"", error);
            Assert.Contains("--partition-key \"customer-42\"", error);
            Assert.Contains("--etag \"\\\"etag-1\\\"\"", error);
        }
    }

    [Fact]
    public async Task CallTool_RmArgumentOrder_DoesNotChangeConfirmedCommandLine()
    {
        var tool = CreateToolOperations();
        var forward = new Dictionary<string, JsonElement>
        {
            ["pattern"] = Json("\"order-123\""),
            ["key"] = Json("\"id\""),
            ["partition-key"] = Json("\"customer-42\""),
            ["etag"] = Json("\"etag-1\""),
        };
        var reversed = forward.Reverse().ToDictionary();

        var errors = new List<string?>();
        foreach (var arguments in new[] { forward, reversed })
        {
            var (_, root, document) = ReadResult(await tool.CallToolHandler(CallContext("rm", arguments), CancellationToken.None));
            using (document)
            {
                errors.Add(root.GetProperty("error").GetString());
            }
        }

        Assert.Contains("rm \"order-123\" --key \"id\" --partition-key \"customer-42\" --etag \"etag-1\"", errors[0]);
        Assert.Equal(errors[0], errors[1]);
    }

    [Theory]
    [InlineData("etag", "command-rm-error-etag_empty")]
    [InlineData("partition-key", "command-rm-error-partition_key_missing_value")]
    public async Task CallTool_RmWithJsonNullSafetyOption_ConfirmedCommandFailsWithoutDeleting(string argumentName, string expectedKey)
    {
        var tool = CreateToolOperations();
        var factory = ShellInterpreter.Instance.App.Commands["rm"];
        var command = (RmCommand)factory.CreateCommand();
        var arguments = new Dictionary<string, JsonElement>
        {
            ["pattern"] = Json("\"order-123\""),
            ["key"] = Json("\"id\""),
            ["partition-key"] = Json("\"customer-42\""),
            [argumentName] = Json("null"),
        };

        foreach (var argument in arguments)
        {
            var option = factory.Options.FirstOrDefault(o => o.Name.Contains(argument.Key));
            var property = option?.PropertyInfo ?? factory.Parameters.First(p => p.Name.Contains(argument.Key)).PropertyInfo;
            property.SetValue(command, argument.Value.GetString());
        }

        var result = await tool.ExecuteToolAsync(
            factory,
            command,
            "rm \"order-123\" --key \"id\" --partition-key \"customer-42\"",
            (_, _, _, _) => new ValueTask<ElicitResult>(new ElicitResult { Action = "accept" }),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsError);
        Assert.Contains(
            Azure.Data.Cosmos.Shell.Util.MessageService.GetString(expectedKey),
            Assert.IsType<TextContentBlock>(Assert.Single(result.Content)).Text);
    }

    [Theory]
    [InlineData("etag", "command-rm-error-etag_empty")]
    [InlineData("partition-key", "command-rm-error-partition_key_missing_value")]
    [InlineData("pk", "command-rm-error-partition_key_missing_value")]
    public async Task CallTool_NullRmSafetyOption_ReturnsErrorBeforeConfirmation(string argumentName, string errorKey)
    {
        var history = ShellInterpreter.Instance.History.ToArray();
        var arguments = new Dictionary<string, JsonElement>
        {
            ["pattern"] = Json("\"order-123\""),
            ["key"] = Json("\"id\""),
            [argumentName] = Json("null"),
        };

        var result = await CreateToolOperations().CallToolHandler(
            CallContext("rm", arguments), TestContext.Current.CancellationToken);

        var (isError, root, document) = ReadResult(result);
        using (document)
        {
            Assert.True(isError);
            Assert.Equal(
                Azure.Data.Cosmos.Shell.Util.MessageService.GetString(errorKey),
                root.GetProperty("error").GetString());
        }

        Assert.Equal(history, ShellInterpreter.Instance.History);
    }

    [Fact]
    public async Task ConfirmDestructive_UserAccepts_ReturnsNull()
    {
        var tool = CreateToolOperations();

        var result = await tool.ConfirmCommandAsync(
            (_, _, _, _) => new ValueTask<ElicitResult>(new ElicitResult { Action = "accept" }),
            "rmdb",
            "rmdb mydb",
            CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task ExecuteTool_ContextChangesDuringConfirmation_RefusesExecution()
    {
        var shell = ShellInterpreter.Instance;
        var originalState = shell.State;
        var command = new TrackingCommand();
        try
        {
            var result = await CreateToolOperations().ExecuteToolAsync(
                shell.App.Commands["rm"], command, "rm test-*",
                (request, _, _, _) =>
                {
                    Assert.Contains("Account:", request.Message);
                    Assert.Contains("Current location:", request.Message);
                    shell.State = new DisconnectedState();
                    shell.State = originalState;
                    return new ValueTask<ElicitResult>(new ElicitResult { Action = "accept" });
                }, CancellationToken.None);

            Assert.True(result.IsError);
            Assert.False(command.Executed);
            Assert.Contains("context changed", Assert.IsType<TextContentBlock>(Assert.Single(result.Content)).Text);
        }
        finally
        {
            shell.State = originalState;
        }
    }

    private sealed class TrackingCommand : CosmosCommand
    {
        public bool Executed { get; private set; }

        public override Task<CommandState> ExecuteAsync(ShellInterpreter shell, CommandState commandState, string commandText, CancellationToken token)
        {
            this.Executed = true;
            return Task.FromResult(commandState);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ExecuteTool_RendersDeferredWarningsAndRestoresInvocationScope(bool fail)
    {
        var shell = ShellInterpreter.Instance;
        var originalMcpPort = shell.McpPort;
        var stderrFile = Path.GetTempFileName();
        var originalErrorRedirect = shell.ErrOutRedirect;
        var originalMcpInvocation = shell.IsMcpInvocation;
        var command = new WarningScopeCommand { ShouldFail = fail };
        try
        {
            shell.McpPort = null;
            shell.ErrOutRedirect = stderrFile;
            shell.IsMcpInvocation = false;

            var result = await CreateToolOperations().ExecuteToolAsync(
                shell.App.Commands["echo"], command, "echo warning-scope", null,
                TestContext.Current.CancellationToken);

            Assert.Equal(fail, result.IsError == true);
            Assert.True(command.WasMcpInvocation);
            Assert.False(shell.IsMcpInvocation);
            Assert.NotNull(command.Warning);
            Assert.True(command.Warning.IsRendered);
            Assert.True(command.WarningWasDeferredDuringExecution);
            var diagnostics = await File.ReadAllTextAsync(stderrFile, TestContext.Current.CancellationToken);
            Assert.Equal(1, diagnostics.Split("mutation warning", StringSplitOptions.None).Length - 1);
            Assert.DoesNotContain("updated mutation warning", diagnostics);
            Assert.Equal(fail, diagnostics.Contains("mutation failed", StringComparison.Ordinal));
            var (_, root, document) = ReadResult(result);
            using (document)
            {
                Assert.Equal("mutation warning", Assert.Single(root.GetProperty("warnings").EnumerateArray()).GetString());
            }
        }
        finally
        {
            shell.McpPort = originalMcpPort;
            shell.ErrOutRedirect = originalErrorRedirect;
            shell.IsMcpInvocation = originalMcpInvocation;
            File.Delete(stderrFile);
        }
    }

    private sealed class WarningScopeCommand : CosmosCommand
    {
        public bool ShouldFail { get; init; }

        public bool WasMcpInvocation { get; private set; }

        public CommandWarning? Warning { get; private set; }

        public bool WarningWasDeferredDuringExecution { get; private set; }

        public override Task<CommandState> ExecuteAsync(ShellInterpreter shell, CommandState commandState, string commandText, CancellationToken token)
        {
            this.WasMcpInvocation = shell.IsMcpInvocation;
            this.Warning = commandState.AddWarning("mutation warning");
            shell.RenderMutationWarnings(commandState);
            commandState.UpdateWarning(this.Warning, "updated mutation warning");
            shell.RenderUpdatedWarnings(commandState);
            commandState.UpdateWarning(this.Warning, "mutation warning");
            shell.RenderWarnings(commandState);
            this.WarningWasDeferredDuringExecution = !this.Warning.IsRendered;
            if (this.ShouldFail)
            {
                throw new CommandException(commandText, "mutation failed");
            }

            return Task.FromResult(commandState);
        }
    }

    [Fact]
    public async Task ExecuteTool_UnchangedContextAfterConfirmation_ExecutesCommand()
    {
        var command = new TrackingCommand();
        var result = await CreateToolOperations().ExecuteToolAsync(
            ShellInterpreter.Instance.App.Commands["rm"], command, "rm test-*",
            (_, _, _, _) => new ValueTask<ElicitResult>(new ElicitResult { Action = "accept" }),
            TestContext.Current.CancellationToken);
        Assert.False(result.IsError == true);
        Assert.True(command.Executed);
    }

    [Theory]
    [InlineData("pwd", null)]
    [InlineData("pwd", "json")]
    [InlineData("pwd", "csv")]
    [InlineData("pwd", "table")]
    [InlineData("help", null)]
    [InlineData("ls", null)]
    [InlineData("ls", "json")]
    [InlineData("ls", "csv")]
    [InlineData("ls", "table")]
    public async Task CallTool_RendersResultLikeTypedCommand(string command, string? sessionFormat)
    {
        var shell = ShellInterpreter.Instance;
        var originalOptions = shell.Options;
        var originalState = shell.State;
        var originalFormat = Environment.GetEnvironmentVariable("COSMOSDB_SHELL_FORMAT");
        var savedConsole = AnsiConsole.Console;
        var savedOut = Console.Out;
        using var output = new StringWriter();
        using var client = Substitute.For<CosmosClient>();
        client.Endpoint.Returns(new Uri("https://example.documents.azure.com/"));
        client.GetDatabaseQueryIterator<DatabaseProperties>().Returns(Substitute.For<FeedIterator<DatabaseProperties>>());
        try
        {
            shell.Options = new Program.CosmosShellOptions { Output = sessionFormat };
            shell.State = command == "ls" ? new ConnectedState(client) : new DisconnectedState();
            Environment.SetEnvironmentVariable("COSMOSDB_SHELL_FORMAT", null);
            AnsiConsole.Console = AnsiConsole.Create(new AnsiConsoleSettings
            {
                Ansi = AnsiSupport.No,
                ColorSystem = ColorSystemSupport.NoColors,
                Out = new AnsiConsoleOutput(output),
            });
            Console.SetOut(output);
            var arguments = command == "help"
                ? new Dictionary<string, JsonElement> { ["command"] = Json("\"connect\""), ["plain"] = Json("true") }
                : null;
            var typedCommand = command == "help" ? "help connect --plain" : command;

            var typed = await shell.ExecuteCommandAsync(typedCommand, TestContext.Current.CancellationToken);
            Assert.False(typed.IsError);
            var expected = output.ToString();
            Assert.False(string.IsNullOrWhiteSpace(expected));
            output.GetStringBuilder().Clear();

            var result = await CreateToolOperations().CallToolHandler(CallContext(command, arguments), TestContext.Current.CancellationToken);

            Assert.False(result.IsError == true);
            var actual = output.ToString();
            var echoEnd = shell.IsMachineMode
                ? 0
                : actual.IndexOf(Environment.NewLine, StringComparison.Ordinal) + Environment.NewLine.Length;
            Assert.Equal(expected, actual[echoEnd..]);
            Assert.True(result.StructuredContent!.Value.TryGetProperty("result", out _));
        }
        finally
        {
            Console.SetOut(savedOut);
            AnsiConsole.Console = savedConsole;
            Environment.SetEnvironmentVariable("COSMOSDB_SHELL_FORMAT", originalFormat);
            shell.State = originalState;
            shell.Options = originalOptions;
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CallTool_EchoWithCsvSessionDefault_PreservesTextResult(bool environmentDefault)
    {
        var shell = ShellInterpreter.Instance;
        var originalOptions = shell.Options;
        var originalFormat = Environment.GetEnvironmentVariable("COSMOSDB_SHELL_FORMAT");
        var savedConsole = AnsiConsole.Console;
        var savedOut = Console.Out;
        using var output = new StringWriter();
        try
        {
            shell.Options = new Program.CosmosShellOptions { Output = environmentDefault ? null : "csv" };
            Environment.SetEnvironmentVariable("COSMOSDB_SHELL_FORMAT", environmentDefault ? "csv" : null);
            AnsiConsole.Console = AnsiConsole.Create(new AnsiConsoleSettings
            {
                Ansi = AnsiSupport.No,
                ColorSystem = ColorSystemSupport.NoColors,
                Out = new AnsiConsoleOutput(output),
            });
            Console.SetOut(output);

            var result = await CreateToolOperations().CallToolHandler(
                CallContext("echo", new Dictionary<string, JsonElement> { ["messages"] = Json("[\"hello\"]") }),
                TestContext.Current.CancellationToken);

            Assert.False(result.IsError == true);
            var root = result.StructuredContent!.Value;
            Assert.Equal("hello", root.GetProperty("result").GetString());
            Assert.Equal("hello", root.GetProperty("outputText").GetString());
            var actual = output.ToString();
            var echoEnd = shell.IsMachineMode
                ? 0
                : actual.IndexOf(Environment.NewLine, StringComparison.Ordinal) + Environment.NewLine.Length;
            Assert.Equal("hello" + Environment.NewLine, actual[echoEnd..]);
        }
        finally
        {
            Console.SetOut(savedOut);
            AnsiConsole.Console = savedConsole;
            Environment.SetEnvironmentVariable("COSMOSDB_SHELL_FORMAT", originalFormat);
            shell.Options = originalOptions;
        }
    }

    public static IEnumerable<object?[]> CommandFailureOutputCases()
    {
        (string Command, string? Action)[] commands =
        [
            ("theme", "use"),
            ("theme", "show"),
            ("theme", "edit"),
            ("theme", null),
            ("help", null),
        ];
        foreach (var (command, action) in commands)
        {
            foreach (var format in new[] { "user", "json", "csv" })
            {
                foreach (var redirect in new[] { false, true })
                {
                    yield return [command, action, format, redirect];
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(CommandFailureOutputCases))]
    public async Task CallTool_CommandFailure_IsDisplayedOnce(string command, string? action, string format, bool redirect)
    {
        const string unknownName = "nonexistent-mcp-test-name";
        var shell = ShellInterpreter.Instance;
        var originalOptions = shell.Options;
        var originalErrorRedirect = shell.ErrOutRedirect;
        var originalErrorAppend = shell.AppendErrRedirection;
        var savedConsole = AnsiConsole.Console;
        var savedOut = Console.Out;
        var savedError = Console.Error;
        using var output = new StringWriter();
        using var diagnostics = new StringWriter();
        var errorFile = Path.GetTempFileName();
        try
        {
            shell.Options = new Program.CosmosShellOptions { Output = format };
            shell.ErrOutRedirect = redirect ? errorFile : null;
            shell.AppendErrRedirection = false;
            AnsiConsole.Console = AnsiConsole.Create(new AnsiConsoleSettings
            {
                Ansi = AnsiSupport.No,
                ColorSystem = ColorSystemSupport.NoColors,
                Out = new AnsiConsoleOutput(output),
            });
            AnsiConsole.Console.Profile.Width = 200;
            Console.SetOut(output);
            Console.SetError(diagnostics);
            var arguments = new Dictionary<string, JsonElement>();
            if (command == "help")
            {
                arguments["command"] = JsonSerializer.SerializeToElement(unknownName);
            }
            else
            {
                arguments["action"] = JsonSerializer.SerializeToElement(action ?? unknownName);
                if (action != null)
                {
                    arguments["name"] = JsonSerializer.SerializeToElement(unknownName);
                }
            }

            var result = await CreateToolOperations().CallToolHandler(
                CallContext(command, arguments), TestContext.Current.CancellationToken);

            Assert.True(result.IsError);
            Assert.Contains(unknownName, result.StructuredContent!.Value.GetProperty("error").GetString());
            var actual = output.ToString();
            if (format == "user")
            {
                var echoEnd = actual.IndexOf(Environment.NewLine, StringComparison.Ordinal) + Environment.NewLine.Length;
                actual = actual[echoEnd..];
            }
            else
            {
                Assert.Empty(actual);
            }

            var errorText = redirect
                ? await File.ReadAllTextAsync(errorFile, TestContext.Current.CancellationToken)
                : diagnostics.ToString();
            Assert.Equal(1, (actual + errorText).Split(unknownName, StringSplitOptions.None).Length - 1);
            if (format != "user")
            {
                using var error = JsonDocument.Parse(errorText);
                Assert.Equal("error", error.RootElement.GetProperty("status").GetString());
                Assert.Contains(unknownName, error.RootElement.GetProperty("error").GetString());
            }

            if (redirect)
            {
                Assert.Empty(diagnostics.ToString());
            }
        }
        finally
        {
            Console.SetOut(savedOut);
            Console.SetError(savedError);
            AnsiConsole.Console = savedConsole;
            shell.Options = originalOptions;
            shell.ErrOutRedirect = originalErrorRedirect;
            shell.AppendErrRedirection = originalErrorAppend;
            File.Delete(errorFile);
        }
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("user", null)]
    [InlineData("json", null)]
    [InlineData("csv", null)]
    [InlineData("table", null)]
    [InlineData(null, "json")]
    [InlineData(null, "csv")]
    [InlineData("json", "csv")]
    [InlineData("csv", "json")]
    public async Task ExecuteTool_RendersSelectedFormatWithoutChangingMcpResult(string? format, string? sessionFormat)
    {
        var shell = ShellInterpreter.Instance;
        var originalOptions = shell.Options;
        var originalFormat = Environment.GetEnvironmentVariable("COSMOSDB_SHELL_FORMAT");
        var savedConsole = AnsiConsole.Console;
        var savedOut = Console.Out;
        using var output = new StringWriter();
        try
        {
            shell.Options = new Program.CosmosShellOptions { Output = sessionFormat };
            Environment.SetEnvironmentVariable("COSMOSDB_SHELL_FORMAT", null);
            AnsiConsole.Console = AnsiConsole.Create(new AnsiConsoleSettings
            {
                Ansi = AnsiSupport.No,
                ColorSystem = ColorSystemSupport.NoColors,
                Out = new AnsiConsoleOutput(output),
            });
            Console.SetOut(output);
            var command = new PresentationCommand { Format = format };
            var expectedState = await command.ExecuteAsync(shell, new CommandState(), "echo", TestContext.Current.CancellationToken);
            shell.PrintState(expectedState);
            var expected = output.ToString();
            Assert.False(string.IsNullOrWhiteSpace(expected));
            output.GetStringBuilder().Clear();

            var result = await CreateToolOperations().ExecuteToolAsync(
                shell.App.Commands["echo"], command, "echo presentation", null, TestContext.Current.CancellationToken);

            var echo = shell.IsMachineMode ? string.Empty : "echo presentation" + Environment.NewLine;
            Assert.Equal(echo + expected, output.ToString());
            Assert.False(result.IsError == true);
            var root = result.StructuredContent!.Value;
            Assert.Equal("value", Assert.Single(root.GetProperty("result").EnumerateArray()).GetProperty("name").GetString());
            Assert.Equal("next-page", root.GetProperty("continuationToken").GetString());
            if ((format ?? sessionFormat) == "csv")
            {
                Assert.Equal(expected.TrimEnd('\r', '\n'), root.GetProperty("outputText").GetString()!.TrimEnd('\r', '\n'));
            }
        }
        finally
        {
            Console.SetOut(savedOut);
            AnsiConsole.Console = savedConsole;
            Environment.SetEnvironmentVariable("COSMOSDB_SHELL_FORMAT", originalFormat);
            shell.Options = originalOptions;
        }
    }

    private sealed class PresentationCommand : CosmosCommand
    {
        [CosmosOption("format")]
        public string? Format { get; init; }

        public override Task<CommandState> ExecuteAsync(ShellInterpreter shell, CommandState commandState, string commandText, CancellationToken token)
        {
            commandState.SetFormat(this.Format);
            commandState.Result = new ShellJson(Json("[{\"name\":\"value\"}]"));
            commandState.RenderUser = () => AnsiConsole.WriteLine("friendly value");
            commandState.IsPage = true;
            commandState.ContinuationToken = "next-page";
            return Task.FromResult(commandState);
        }
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task ExecuteTool_ReturnedFailure_IsVisibleAndPreservesStructuredResult(bool structured, bool machineMode)
    {
        var shell = ShellInterpreter.Instance;
        var originalOptions = shell.Options;
        var savedConsole = AnsiConsole.Console;
        var savedOut = Console.Out;
        var savedError = Console.Error;
        using var output = new StringWriter();
        using var diagnostics = new StringWriter();
        var exception = new CommandException("echo", "terminal failure");
        CommandState state = structured
            ? new StructuredErrorCommandState(exception, new ShellJson(Json("{\"failed\":1}")))
            : new ErrorCommandState(exception);
        state.AddWarning("terminal warning");
        try
        {
            shell.Options = new Program.CosmosShellOptions { Output = machineMode ? "json" : "user" };
            AnsiConsole.Console = AnsiConsole.Create(new AnsiConsoleSettings
            {
                Ansi = AnsiSupport.No,
                ColorSystem = ColorSystemSupport.NoColors,
                Out = new AnsiConsoleOutput(output),
            });
            Console.SetOut(output);
            Console.SetError(diagnostics);

            var result = await CreateToolOperations().ExecuteToolAsync(
                shell.App.Commands["echo"], new ResultCommand(state), "echo failure", null, TestContext.Current.CancellationToken);

            Assert.True(result.IsError);
            var root = result.StructuredContent!.Value;
            Assert.Contains("terminal failure", root.GetProperty("error").GetString());
            Assert.Equal("terminal warning", Assert.Single(root.GetProperty("warnings").EnumerateArray()).GetString());
            Assert.True(state.OutputRendered);
            var combinedOutput = $"{output}{diagnostics}";
            Assert.Contains("terminal warning", combinedOutput);
            if (structured)
            {
                Assert.Equal(1, root.GetProperty("result").GetProperty("failed").GetInt32());
                Assert.Contains("\"failed\"", combinedOutput);
            }
            else
            {
                Assert.Contains("terminal failure", combinedOutput);
            }
        }
        finally
        {
            Console.SetOut(savedOut);
            Console.SetError(savedError);
            AnsiConsole.Console = savedConsole;
            shell.Options = originalOptions;
        }
    }

    [Theory]
    [InlineData(false, null)]
    [InlineData(false, 0.0)]
    [InlineData(false, 2.5)]
    [InlineData(true, null)]
    [InlineData(true, 0.0)]
    [InlineData(true, 2.5)]
    public async Task ExecuteTool_RenderingFailure_IsReportedToTerminalAndMcpClient(bool verbose, double? requestCharge)
    {
        var shell = ShellInterpreter.Instance;
        var originalOptions = shell.Options;
        var savedConsole = AnsiConsole.Console;
        using var output = new StringWriter();
        try
        {
            shell.Options = new Program.CosmosShellOptions { Output = "user", Verbose = verbose };
            AnsiConsole.Console = AnsiConsole.Create(new AnsiConsoleSettings
            {
                Ansi = AnsiSupport.No,
                ColorSystem = ColorSystemSupport.NoColors,
                Out = new AnsiConsoleOutput(output),
            });
            var state = new CommandState
            {
                RenderUser = () => throw new InvalidOperationException("rendering failed"),
                RequestCharge = requestCharge,
            };

            var result = await CreateToolOperations().ExecuteToolAsync(
                shell.App.Commands["echo"], new ResultCommand(state), "echo render", null, TestContext.Current.CancellationToken);

            Assert.True(result.IsError);
            Assert.Contains("rendering failed", output.ToString());
            Assert.Contains("rendering failed", result.StructuredContent!.Value.GetProperty("error").GetString());
            var hasRequestCharge = result.StructuredContent.Value.TryGetProperty("requestCharge", out var charge);
            Assert.Equal(requestCharge.HasValue, hasRequestCharge);
            if (requestCharge.HasValue)
            {
                Assert.Equal(requestCharge.Value, charge.GetDouble());
            }
            Assert.False(shell.IsMcpInvocation);
        }
        finally
        {
            AnsiConsole.Console = savedConsole;
            shell.Options = originalOptions;
        }
    }

    private sealed class ResultCommand(CommandState result) : CosmosCommand
    {
        public override Task<CommandState> ExecuteAsync(ShellInterpreter shell, CommandState commandState, string commandText, CancellationToken token)
            => Task.FromResult(result);
    }

    [Fact]
    public async Task ExecuteTool_WithoutAnsiTerminal_EchoesPlainlyAndStillExecutes()
    {
        var command = new TrackingCommand();
        using var plain = new StringWriter();

        var savedConsole = AnsiConsole.Console;
        var savedOut = Console.Out;
        try
        {
            AnsiConsole.Console = AnsiConsole.Create(new AnsiConsoleSettings
            {
                Ansi = AnsiSupport.No,
                ColorSystem = ColorSystemSupport.NoColors,
                Out = new AnsiConsoleOutput(plain),
            });
            Console.SetOut(plain);

            var result = await CreateToolOperations().ExecuteToolAsync(
                ShellInterpreter.Instance.App.Commands["rm"], command, "rm test-*",
                (_, _, _, _) => new ValueTask<ElicitResult>(new ElicitResult { Action = "accept" }),
                TestContext.Current.CancellationToken);

            Assert.False(result.IsError == true);
            Assert.True(command.Executed);
        }
        finally
        {
            Console.SetOut(savedOut);
            AnsiConsole.Console = savedConsole;
        }

        Assert.Contains("rm test-*", plain.ToString(), StringComparison.Ordinal);
        Assert.Equal("rm test-*", ShellInterpreter.Instance.History.ToArray()[^1]);
    }

    [Theory]
    [InlineData("decline")]
    [InlineData("cancel")]
    public async Task ConfirmDestructive_UserDeclines_ReturnsErrorAndDoesNotExecute(string action)
    {
        var tool = CreateToolOperations();

        var result = await tool.ConfirmCommandAsync(
            (_, _, _, _) => new ValueTask<ElicitResult>(new ElicitResult { Action = action }),
            "rmdb",
            "rmdb mydb",
            CancellationToken.None);

        Assert.NotNull(result);
        var (isError, root, document) = ReadResult(result!);
        using (document)
        {
            Assert.True(isError);
            var error = root.GetProperty("error").GetString();
            Assert.Contains("was not approved by the user", error);
            Assert.Contains(action, error);
        }
    }

    [Fact]
    public async Task ConfirmDestructive_ElicitationThrows_ReturnsErrorAndDoesNotExecute()
    {
        var tool = CreateToolOperations();

        var result = await tool.ConfirmCommandAsync(
            (_, _, _, _) => throw new InvalidOperationException("boom"),
            "rmdb",
            "rmdb mydb",
            CancellationToken.None);

        Assert.NotNull(result);
        var (isError, root, document) = ReadResult(result!);
        using (document)
        {
            Assert.True(isError);
            var error = root.GetProperty("error").GetString();
            Assert.Contains("could not be completed", error);
            Assert.Contains("InvalidOperationException", error);
            Assert.DoesNotContain("boom", error);
        }
    }

    [Fact]
    public async Task CallTool_PositionalArgumentsOutOfOrder_DisplaysDeclarationOrder()
    {
        var tool = CreateToolOperations();
        var arguments = new Dictionary<string, JsonElement>
        {
            ["force"] = Json("true"),
            ["name"] = Json("\"OldDb\""),
        };

        var result = await tool.CallToolHandler(CallContext("rmdb", arguments), CancellationToken.None);

        var (isError, root, document) = ReadResult(result);
        using (document)
        {
            Assert.True(isError);
            Assert.Contains("rmdb \"OldDb\" \"True\"", root.GetProperty("error").GetString(), StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task CallTool_PositionalGap_ReturnsErrorWithoutExecuting()
    {
        var tool = CreateToolOperations();
        var arguments = new Dictionary<string, JsonElement>
        {
            ["path"] = Json("\"dark.json\""),
        };

        var result = await tool.CallToolHandler(CallContext("theme", arguments), CancellationToken.None);

        var (isError, root, document) = ReadResult(result);
        using (document)
        {
            Assert.True(isError);
            var error = root.GetProperty("error").GetString();
            Assert.Contains("'path'", error, StringComparison.Ordinal);
            Assert.Contains("'action'", error, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void FindPositionalGap_DetectsOmittedAndNullPredecessors()
    {
        var parameters = ShellInterpreter.Instance.App.Commands["theme"].Parameters;

        Assert.NotNull(ToolOperations.FindPositionalGap(parameters, new Dictionary<Parameter, object?> { [parameters[2]] = "dark.json" }));
        Assert.NotNull(ToolOperations.FindPositionalGap(parameters, new Dictionary<Parameter, object?> { [parameters[0]] = null, [parameters[1]] = "dark" }));
        Assert.Null(ToolOperations.FindPositionalGap(parameters, new Dictionary<Parameter, object?> { [parameters[0]] = "show", [parameters[1]] = "dark" }));
    }

    [Fact]
    public void FormatPositionalsForHistory_RendersContiguousValuesAndExpandsArrays()
    {
        var parameters = ShellInterpreter.Instance.App.Commands["theme"].Parameters;
        var values = new Dictionary<Parameter, object?> { [parameters[0]] = "show", [parameters[1]] = "dark" };
        Assert.Equal(" \"show\" \"dark\"", ToolOperations.FormatPositionalsForHistory(parameters, values));

        var echoParameters = ShellInterpreter.Instance.App.Commands["echo"].Parameters;
        var echoValues = new Dictionary<Parameter, object?> { [echoParameters[0]] = new[] { "hello", "world" } };
        Assert.Equal(" \"hello\" \"world\"", ToolOperations.FormatPositionalsForHistory(echoParameters, echoValues));
    }

    [Fact]
    public void HistoryFormatting_UsesInvariantCultureForOptionsAndPositionals()
    {
        var originalCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");

            var intervalOption = ShellInterpreter.Instance.App.Commands["watch"].Options.Single(o => o.Name[0] == "interval");
            Assert.Equal(" --interval \"1.5\"", ToolOperations.FormatOptionForHistory(intervalOption, 1.5d));

            var echoParameters = ShellInterpreter.Instance.App.Commands["echo"].Parameters;
            var echoValues = new Dictionary<Parameter, object?> { [echoParameters[0]] = new object?[] { 1.5d, 2.5d } };
            Assert.Equal(" \"1.5\" \"2.5\"", ToolOperations.FormatPositionalsForHistory(echoParameters, echoValues));
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task FormatOptionForHistory_BooleanRoundTripsWithoutAddingAFilter(bool recursive)
    {
        var shell = ShellInterpreter.Instance;
        var factory = shell.App.Commands["dir"];
        var option = factory.Options.Single(o => o.Name[0] == "recursive");
        var parser = new StatementParser("dir" + ToolOperations.FormatOptionForHistory(option, recursive));
        var statement = Assert.IsType<CommandStatement>(Assert.Single(parser.ParseStatements()));
        var command = Assert.IsType<DirCommand>(await statement.CreateCommandAsync(factory, shell, new CommandState(), TestContext.Current.CancellationToken));

        Assert.Equal(recursive, command.Recursive);
        Assert.Null(command.Filter);
    }

    [Fact]
    public async Task CallTool_NullNullableValueOption_IsOmitted()
    {
        var tool = CreateToolOperations();
        var shell = ShellInterpreter.Instance;
        var originalState = shell.State;
        var arguments = new Dictionary<string, JsonElement>
        {
            ["query"] = Json("\"SELECT * FROM c\""),
            ["max"] = Json("null"),
        };

        try
        {
            shell.State = new DisconnectedState();

            var result = await tool.CallToolHandler(CallContext("query", arguments), CancellationToken.None);

            var (isError, root, document) = ReadResult(result);
            using (document)
            {
                Assert.True(isError);
                Assert.DoesNotContain("Invalid value", root.GetProperty("error").GetString(), StringComparison.Ordinal);
            }

            Assert.Equal("query \"SELECT * FROM c\"", shell.History.ToArray()[^1]);
        }
        finally
        {
            shell.State = originalState;
        }
    }

    [Fact]
    public async Task CallTool_NullStringOption_IsOmitted()
    {
        var tool = CreateToolOperations();
        var shell = ShellInterpreter.Instance;
        var originalState = shell.State;
        var arguments = new Dictionary<string, JsonElement>
        {
            ["query"] = Json("\"SELECT * FROM c\""),
            ["database"] = Json("null"),
        };

        try
        {
            shell.State = new DisconnectedState();

            var result = await tool.CallToolHandler(CallContext("query", arguments), CancellationToken.None);

            var (isError, root, document) = ReadResult(result);
            using (document)
            {
                Assert.True(isError);
                Assert.DoesNotContain("Invalid value", root.GetProperty("error").GetString(), StringComparison.Ordinal);
            }

            Assert.Equal("query \"SELECT * FROM c\"", shell.History.ToArray()[^1]);
        }
        finally
        {
            shell.State = originalState;
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CallTool_PrintWithoutKey_ReportsMissingKey(bool explicitNull)
    {
        var tool = CreateToolOperations();
        var arguments = new Dictionary<string, JsonElement>
        {
            ["id"] = Json("\"item-1\""),
        };
        if (explicitNull)
        {
            arguments["key"] = Json("null");
        }

        var result = await tool.CallToolHandler(CallContext("print", arguments), TestContext.Current.CancellationToken);
        var (isError, root, document) = ReadResult(result);
        using (document)
        {
            Assert.True(isError);
            Assert.Contains(
                Azure.Data.Cosmos.Shell.Util.MessageService.GetString("command-print-error-missing_key"),
                root.GetProperty("error").GetString());
        }
    }

    [Theory]
    [InlineData("partition-key")]
    [InlineData("pk")]
    public async Task CallTool_PrintWithRemovedPartitionKeyOption_IsUnknownArgument(string option)
    {
        var tool = CreateToolOperations();
        var arguments = new Dictionary<string, JsonElement>
        {
            ["id"] = Json("\"item-1\""),
            ["key"] = Json("\"680\""),
            [option] = Json("\"680\""),
        };

        var result = await tool.CallToolHandler(CallContext("print", arguments), TestContext.Current.CancellationToken);
        var (isError, root, document) = ReadResult(result);
        using (document)
        {
            Assert.True(isError);
            Assert.StartsWith($"Unknown argument '{option}' for command 'print'.", root.GetProperty("error").GetString());
        }
    }

    [Theory]
    [InlineData("680")]
    [InlineData("\"680\"")]
    [InlineData("[1001,\"customer-1001\"]")]
    [InlineData("true")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("[\"tenant-1\",{}]")]
    [InlineData("customer-1")]
    public async Task CallTool_PrintWithTypedKey_Binds(string value)
    {
        var tool = CreateToolOperations();
        var shell = ShellInterpreter.Instance;
        var originalState = shell.State;
        try
        {
            shell.State = new DisconnectedState();
            var arguments = new Dictionary<string, JsonElement>
            {
                ["id"] = Json("\"item-1\""),
                ["key"] = JsonSerializer.SerializeToElement(value),
            };

            var result = await tool.CallToolHandler(CallContext("print", arguments), TestContext.Current.CancellationToken);
            var (isError, root, document) = ReadResult(result);
            using (document)
            {
                Assert.True(isError);
                Assert.Equal($"Error executing command 'print': {new NotConnectedException("print").Message}", root.GetProperty("error").GetString());
            }
        }
        finally
        {
            shell.State = originalState;
        }
    }

    [Fact]
    public async Task CallTool_UnknownArgument_ReturnsErrorListingKnownArguments()
    {
        var tool = CreateToolOperations();
        var arguments = new Dictionary<string, JsonElement>
        {
            ["bogus"] = Json("\"value\""),
        };

        var result = await tool.CallToolHandler(CallContext("echo", arguments), CancellationToken.None);

        var (isError, root, document) = ReadResult(result);
        using (document)
        {
            Assert.True(isError);
            var error = root.GetProperty("error").GetString();
            Assert.Contains("Unknown argument 'bogus'", error);
            Assert.Contains("Known arguments:", error);
        }
    }

    [Fact]
    public async Task CallTool_MissingRequiredParameter_ReturnsError()
    {
        var tool = CreateToolOperations();

        // 'query' requires the 'query' parameter; supplying none triggers the missing-required path.
        var result = await tool.CallToolHandler(CallContext("query"), CancellationToken.None);

        var (isError, root, document) = ReadResult(result);
        using (document)
        {
            Assert.True(isError);
            Assert.Contains("Missing required parameter", root.GetProperty("error").GetString());
        }
    }

    [Theory]
    [InlineData("query", "query")]
    [InlineData("batch", "subcommand")]
    public async Task CallTool_NullRequiredParameter_ReturnsMissingParameterError(string command, string parameter)
    {
        var tool = CreateToolOperations();
        var arguments = new Dictionary<string, JsonElement>
        {
            [parameter] = Json("null"),
        };

        var result = await tool.CallToolHandler(CallContext(command, arguments), CancellationToken.None);

        var (isError, root, document) = ReadResult(result);
        using (document)
        {
            Assert.True(isError);
            Assert.Contains("Missing required parameter", root.GetProperty("error").GetString());
        }
    }

    [Theory]
    [InlineData("begin")]
    [InlineData("add")]
    [InlineData("execute")]
    [InlineData("exec")]
    [InlineData("commit")]
    [InlineData("cancel")]
    [InlineData("abort")]
    [InlineData("status")]
    [InlineData("show")]
    public async Task CallTool_StatefulBatchSubcommand_ReturnsError(string subcommand)
    {
        var tool = CreateToolOperations();
        var arguments = new Dictionary<string, JsonElement>
        {
            ["subcommand"] = Json($"\"{subcommand}\""),
        };

        var result = await tool.CallToolHandler(CallContext("batch", arguments), CancellationToken.None);

        var (isError, root, document) = ReadResult(result);
        using (document)
        {
            Assert.True(isError);
            var error = root.GetProperty("error").GetString();
            Assert.Contains("only the stateless 'batch run'", error);
            Assert.Contains("manually in the shell", error);
        }
    }

    [Fact]
    public async Task CallTool_WhitespaceBatchSubcommand_ReturnsMissingSubcommandError()
    {
        var tool = CreateToolOperations();
        var arguments = new Dictionary<string, JsonElement>
        {
            ["subcommand"] = Json("\"   \""),
        };

        var result = await tool.CallToolHandler(CallContext("batch", arguments), CancellationToken.None);

        var (isError, root, document) = ReadResult(result);
        using (document)
        {
            Assert.True(isError);
            var error = root.GetProperty("error").GetString();
            Assert.Contains("subcommand", error, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("only the stateless 'batch run'", error);
        }
    }

    [Fact]
    public async Task CallTool_InvalidValueType_ReturnsSanitizedError()
    {
        var tool = CreateToolOperations();
        var arguments = new Dictionary<string, JsonElement>
        {
            // 'max' is an integer option; a non-numeric string cannot convert.
            ["max"] = Json("\"not-a-number\""),
        };

        var result = await tool.CallToolHandler(CallContext("query", arguments), CancellationToken.None);

        var (isError, root, document) = ReadResult(result);
        using (document)
        {
            Assert.True(isError);
            var error = root.GetProperty("error").GetString();
            Assert.Contains("Invalid value for option '--max'", error);
            // The offending raw value must never be echoed back (secret-redaction contract).
            Assert.DoesNotContain("not-a-number", error);
        }
    }

    [Theory]
    [InlineData("42")]
    [InlineData("null")]
    public async Task CallTool_InvalidContinuationType_ReturnsError(string continuationJson)
    {
        var tool = CreateToolOperations();
        var arguments = new Dictionary<string, JsonElement>
        {
            ["query"] = Json("\"SELECT * FROM c\""),
            ["continuation"] = Json(continuationJson),
        };

        var result = await tool.CallToolHandler(CallContext("query", arguments), CancellationToken.None);

        var (isError, root, document) = ReadResult(result);
        using (document)
        {
            Assert.True(isError);
            Assert.Equal(
                "Invalid value for MCP argument 'continuation'. Expected a non-null string.",
                root.GetProperty("error").GetString());
        }
    }

    [Fact]
    public async Task CallTool_EchoCommand_ReturnsSuccessResult()
    {
        var tool = CreateToolOperations();
        var history = ShellInterpreter.Instance.History.ToArray();
        using var output = new StringWriter();

        // History drops duplicates, so the entry must be unique to this test to grow the history.
        var unique = "world-" + Guid.NewGuid().ToString("N");
        var arguments = new Dictionary<string, JsonElement>
        {
            ["messages"] = Json($"[\"hello\", \"{unique}\"]"),
        };

        var saved = AnsiConsole.Console;
        try
        {
            AnsiConsole.Console = AnsiConsole.Create(new AnsiConsoleSettings
            {
                Ansi = AnsiSupport.Yes,
                ColorSystem = ColorSystemSupport.NoColors,
                Out = new AnsiConsoleOutput(output),
            });

            var result = await tool.CallToolHandler(CallContext("echo", arguments), CancellationToken.None);

            Assert.Contains("echo", output.ToString(), StringComparison.Ordinal);
            var recorded = ShellInterpreter.Instance.History.ToArray();
            Assert.Equal(history.Length + 1, recorded.Length);
            Assert.Equal($"echo \"hello\" \"{unique}\"", recorded[^1]);
            Assert.Single(recorded, entry => entry == recorded[^1]);

            var (isError, root, document) = ReadResult(result);
            using (document)
            {
                Assert.False(isError);
                Assert.Equal($"hello {unique}", root.GetProperty("result").GetString());
                Assert.True(root.TryGetProperty("currentLocation", out _));
            }
        }
        finally
        {
            AnsiConsole.Console = saved;
        }
    }

    [Fact]
    public async Task CallTool_AfterSharedTokenSourceDisposedExternally_StillReturnsSuccessResult()
    {
        // Reproduces the startup `--connect` bug: Program.cs captures
        // ShellInterpreter.UserCancellationTokenSource in a `using`, disposing the shared
        // static token the instant the initial connect finished. Every MCP tool call
        // afterward hit ToolOperations.OnCallToolsAsync -> CancelPrompt() ->
        // currentTokenSource.Cancel(), which threw ObjectDisposedException on an object
        // still referenced by the static field. Simulate that exact precondition here
        // without touching Program.cs's process-level startup path.
        using (ShellInterpreter.UserCancellationTokenSource)
        {
            // Disposed on scope exit while still being the shared static instance.
        }

        var tool = CreateToolOperations();
        var arguments = new Dictionary<string, JsonElement>
        {
            ["messages"] = Json("[\"hello\", \"world\"]"),
        };

        var saved = AnsiConsole.Console;
        try
        {
            AnsiConsole.Console = AnsiConsole.Create(new AnsiConsoleSettings
            {
                Ansi = AnsiSupport.Yes,
                ColorSystem = ColorSystemSupport.NoColors,
                Out = new AnsiConsoleOutput(new StringWriter()),
            });

            var result = await tool.CallToolHandler(CallContext("echo", arguments), CancellationToken.None);

            var (isError, root, document) = ReadResult(result);
            using (document)
            {
                Assert.False(isError);
                Assert.Equal("hello world", root.GetProperty("result").GetString());
            }
        }
        finally
        {
            AnsiConsole.Console = saved;
        }
    }

    [Fact]
    public async Task ListTools_ReturnsRegisteredTools()
    {
        var tool = CreateToolOperations();

        var result = await tool.ListToolsHandler(ListContext(), CancellationToken.None);

        Assert.NotEmpty(result.Tools);
        Assert.Contains(result.Tools, t => t.Name == "query");
        Assert.Contains(result.Tools, t => t.Name == "echo");
    }

    [Fact]
    public void ConfirmationRequestState_RoundTripsOnlyForTheSameCommand()
    {
        var state = ConfirmationRequestState.Create("rmdb mydb", 42);

        Assert.True(ConfirmationRequestState.TryRead(state, "rmdb mydb", out var version));
        Assert.Equal(42, version);
        Assert.False(ConfirmationRequestState.TryRead(state, "rmdb otherdb", out _));
    }

    [Fact]
    public void ConfirmationRequestState_CanBeReadOnlyOnce()
    {
        var state = ConfirmationRequestState.Create("rmdb mydb", 42);

        Assert.True(ConfirmationRequestState.TryRead(state, "rmdb mydb", out _));
        Assert.False(ConfirmationRequestState.TryRead(state, "rmdb mydb", out _));
    }

    [Fact]
    public void ConfirmationRequestState_DropsOldestBeyondMaxPending()
    {
        var oldest = ConfirmationRequestState.Create("rmdb oldest", 1);
        var states = Enumerable.Range(0, ConfirmationRequestState.MaxPending)
            .Select(index => ConfirmationRequestState.Create($"rmdb db{index}", 1))
            .ToArray();

        Assert.False(ConfirmationRequestState.TryRead(oldest, "rmdb oldest", out _));
        Assert.True(ConfirmationRequestState.TryRead(states[^1], $"rmdb db{ConfirmationRequestState.MaxPending - 1}", out _));
    }

    [Fact]
    public void ConfirmationRequestState_ExpiresAfterLifetime()
    {
        var state = ConfirmationRequestState.Create("rmdb mydb", 42);

        Assert.False(ConfirmationRequestState.TryRead(
            state, "rmdb mydb", DateTimeOffset.UtcNow + ConfirmationRequestState.Lifetime + TimeSpan.FromSeconds(1), out _));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-a-state")]
    [InlineData("Zm9v.YmFy")]
    public void ConfirmationRequestState_RejectsMissingOrForgedState(string? state)
    {
        Assert.False(ConfirmationRequestState.TryRead(state, "rmdb mydb", out _));
    }

    [Fact]
    public void ConfirmationRequestState_RejectsTamperedPayload()
    {
        var state = ConfirmationRequestState.Create("rmdb mydb", 1);
        var signature = state[(state.IndexOf('.') + 1)..];
        var forgedPayload = Microsoft.AspNetCore.WebUtilities.WebEncoders.Base64UrlEncode(
            System.Text.Encoding.UTF8.GetBytes("1\nrmdb otherdb"));

        Assert.False(ConfirmationRequestState.TryRead(forgedPayload + "." + signature, "rmdb otherdb", out _));
    }

    [Fact]
    public async Task ExecuteTool_MrtrPrompt_RequestsConfirmationWithoutExecuting()
    {
        var command = new TrackingCommand();
        var shell = ShellInterpreter.Instance;

        var exception = await Assert.ThrowsAsync<InputRequiredException>(() => CreateToolOperations().ExecuteToolAsync(
            shell.App.Commands["rm"], command, "rm test-*",
            (request, stateVersion, _, confirmationCommandLine) => throw new InputRequiredException(
                inputRequests: new Dictionary<string, InputRequest> { ["confirm"] = InputRequest.ForElicitation(request) },
                requestState: ConfirmationRequestState.Create(confirmationCommandLine, stateVersion)),
            TestContext.Current.CancellationToken));

        Assert.False(command.Executed);
        var inputRequest = Assert.Single(exception.Result.InputRequests!);
        Assert.Equal("confirm", inputRequest.Key);
        Assert.Contains("rm test-*", inputRequest.Value.ElicitationParams!.Message);
        Assert.True(ConfirmationRequestState.TryRead(exception.Result.RequestState, "rm test-*", out var version));
        Assert.Equal(shell.StateVersion, version);
    }

    [Fact]
    public async Task ExecuteTool_AcceptedConfirmationResponse_ExecutesCommand()
    {
        var command = new TrackingCommand();
        var shell = ShellInterpreter.Instance;

        var result = await CreateToolOperations().ExecuteToolAsync(
            shell.App.Commands["rm"], command, "rm test-*", null,
            TestContext.Current.CancellationToken,
            ConfirmationRetry("accept", ConfirmationRequestState.Create("rm test-*", shell.StateVersion)));

        Assert.False(result.IsError == true);
        Assert.True(command.Executed);
    }

    [Fact]
    public async Task ExecuteTool_ReplayedConfirmationResponse_DoesNotExecuteAgain()
    {
        var shell = ShellInterpreter.Instance;
        var retry = ConfirmationRetry("accept", ConfirmationRequestState.Create("rm test-*", shell.StateVersion));
        var first = new TrackingCommand();
        var replayed = new TrackingCommand();

        await CreateToolOperations().ExecuteToolAsync(
            shell.App.Commands["rm"], first, "rm test-*", null, TestContext.Current.CancellationToken, retry);
        var result = await CreateToolOperations().ExecuteToolAsync(
            shell.App.Commands["rm"], replayed, "rm test-*", null, TestContext.Current.CancellationToken, retry);

        Assert.True(first.Executed);
        Assert.True(result.IsError);
        Assert.False(replayed.Executed);
    }

    [Theory]
    [InlineData("decline")]
    [InlineData("cancel")]
    public async Task ExecuteTool_DeclinedConfirmationResponse_DoesNotExecute(string action)
    {
        var command = new TrackingCommand();
        var shell = ShellInterpreter.Instance;

        var result = await CreateToolOperations().ExecuteToolAsync(
            shell.App.Commands["rm"], command, "rm test-*", null,
            TestContext.Current.CancellationToken,
            ConfirmationRetry(action, ConfirmationRequestState.Create("rm test-*", shell.StateVersion)));

        Assert.True(result.IsError);
        Assert.False(command.Executed);
        Assert.Contains("was not approved by the user", Assert.IsType<TextContentBlock>(Assert.Single(result.Content)).Text);
    }

    [Fact]
    public async Task ExecuteTool_ConfirmationResponseForOtherCommand_DoesNotExecute()
    {
        var command = new TrackingCommand();
        var shell = ShellInterpreter.Instance;

        var result = await CreateToolOperations().ExecuteToolAsync(
            shell.App.Commands["rm"], command, "rm *", null,
            TestContext.Current.CancellationToken,
            ConfirmationRetry("accept", ConfirmationRequestState.Create("rm test-*", shell.StateVersion)));

        Assert.True(result.IsError);
        Assert.False(command.Executed);
        Assert.Contains("does not match this command", Assert.IsType<TextContentBlock>(Assert.Single(result.Content)).Text);
    }

    [Fact]
    public async Task ExecuteTool_ContextChangedBetweenConfirmationRounds_DoesNotExecute()
    {
        var shell = ShellInterpreter.Instance;
        var originalState = shell.State;
        var command = new TrackingCommand();
        var requestState = ConfirmationRequestState.Create("rm test-*", shell.StateVersion);
        try
        {
            shell.State = new DisconnectedState();
            shell.State = originalState;

            var result = await CreateToolOperations().ExecuteToolAsync(
                shell.App.Commands["rm"], command, "rm test-*", null,
                TestContext.Current.CancellationToken,
                ConfirmationRetry("accept", requestState));

            Assert.True(result.IsError);
            Assert.False(command.Executed);
            Assert.Contains("context changed", Assert.IsType<TextContentBlock>(Assert.Single(result.Content)).Text);
        }
        finally
        {
            shell.State = originalState;
        }
    }

    private static CallToolRequestParams ConfirmationRetry(string action, string requestState)
    {
        return new CallToolRequestParams
        {
            Name = "rm",
            RequestState = requestState,
            InputResponses = new Dictionary<string, InputResponse>
            {
                ["confirm"] = InputResponse.FromElicitResult(new ElicitResult { Action = action }),
            },
        };
    }
}
