// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation.  All rights reserved.
// ------------------------------------------------------------

namespace CosmosShell.Tests.CommandTests;

using System.Net;
using System.Text.Json;
using Azure;
using Azure.Core;
using Azure.Data.Cosmos.Shell.Commands;
using Azure.Data.Cosmos.Shell.Core;
using Azure.Data.Cosmos.Shell.Mcp;
using Azure.Data.Cosmos.Shell.States;
using Azure.ResourceManager;
using Azure.ResourceManager.CosmosDB;
using Azure.ResourceManager.CosmosDB.Models;
using Microsoft.Azure.Cosmos;
using ModelContextProtocol.Protocol;
using NSubstitute;
using ModelReaderWriter = System.ClientModel.Primitives.ModelReaderWriter;

public class ThroughputReplacementStatusTests
{
    [Theory]
    [InlineData(false, "show", "True", true)]
    [InlineData(true, "show", "false", false)]
    [InlineData(false, "show", null, null)]
    [InlineData(false, "show", "", null)]
    [InlineData(true, "set", "true", true)]
    [InlineData(false, "set", "False", false)]
    [InlineData(true, "set", null, null)]
    [InlineData(true, "set", "unknown", null)]
    [InlineData(true, "dry-run", "true", true)]
    public async Task DataPlane_ReportsObservedStatus(bool isContainer, string operation, string? pending, bool? expected)
    {
        var client = Substitute.For<CosmosClient>();
        var database = Substitute.For<Database>();
        var container = Substitute.For<Container>();
        client.GetDatabase("db").Returns(database);
        database.GetContainer("items").Returns(container);
        var databaseRead = Substitute.For<DatabaseResponse>();
        var containerRead = Substitute.For<ContainerResponse>();
        databaseRead.StatusCode.Returns(HttpStatusCode.OK);
        containerRead.StatusCode.Returns(HttpStatusCode.OK);
        database.ReadAsync(cancellationToken: Arg.Any<CancellationToken>()).Returns(databaseRead);
        container.ReadContainerAsync(cancellationToken: Arg.Any<CancellationToken>()).Returns(containerRead);

        var read = CreateDataPlaneResponse(operation == "set" ? (expected == true ? "false" : "true") : pending);
        var write = CreateDataPlaneResponse(pending);
        database.ReadThroughputAsync(Arg.Any<RequestOptions>(), Arg.Any<CancellationToken>()).Returns(read);
        container.ReadThroughputAsync(Arg.Any<RequestOptions>(), Arg.Any<CancellationToken>()).Returns(read);
        database.ReplaceThroughputAsync(Arg.Any<ThroughputProperties>(), cancellationToken: Arg.Any<CancellationToken>()).Returns(write);
        container.ReplaceThroughputAsync(Arg.Any<ThroughputProperties>(), cancellationToken: Arg.Any<CancellationToken>()).Returns(write);

        await AssertOutputAsync(new ConnectedState(client), isContainer, operation, expected);
    }

    [Theory]
    [InlineData(false, "show", "True", true)]
    [InlineData(true, "show", "false", false)]
    [InlineData(false, "show", null, null)]
    [InlineData(true, "show", "unknown", null)]
    [InlineData(true, "set", "true", true)]
    [InlineData(false, "set", "False", false)]
    [InlineData(true, "set", null, null)]
    public async Task Arm_ReportsObservedStatus(bool isContainer, string operation, string? pending, bool? expected)
    {
        var account = Substitute.For<CosmosDBAccountResource>();
        account.Data.Returns(ModelReaderWriter.Read<CosmosDBAccountData>(BinaryData.FromString("""{"location":"westus"}"""))!);
        var databases = Substitute.For<CosmosDBSqlDatabaseCollection>();
        var database = Substitute.For<CosmosDBSqlDatabaseResource>();
        account.GetCosmosDBSqlDatabases().Returns(databases);
        databases.GetIfExistsAsync("db", Arg.Any<CancellationToken>())
            .Returns((NullableResponse<CosmosDBSqlDatabaseResource>)Response.FromValue(database, Substitute.For<Response>()));
        var containers = Substitute.For<CosmosDBSqlContainerCollection>();
        var container = Substitute.For<CosmosDBSqlContainerResource>();
        database.GetCosmosDBSqlContainers().Returns(containers);
        containers.GetIfExistsAsync("items", Arg.Any<CancellationToken>())
            .Returns((NullableResponse<CosmosDBSqlContainerResource>)Response.FromValue(container, Substitute.For<Response>()));

        var databaseSetting = Substitute.For<CosmosDBSqlDatabaseThroughputSettingResource>();
        var containerSetting = Substitute.For<CosmosDBSqlContainerThroughputSettingResource>();
        database.GetCosmosDBSqlDatabaseThroughputSetting().Returns(databaseSetting);
        container.GetCosmosDBSqlContainerThroughputSetting().Returns(containerSetting);
        var read = CreateArmData(operation == "set" ? (expected == true ? "false" : "true") : pending);
        databaseSetting.Data.Returns(read);
        containerSetting.Data.Returns(read);
        databaseSetting.GetAsync(Arg.Any<CancellationToken>()).Returns(Response.FromValue(databaseSetting, Substitute.For<Response>()));
        containerSetting.GetAsync(Arg.Any<CancellationToken>()).Returns(Response.FromValue(containerSetting, Substitute.For<Response>()));

        var write = CreateArmData(pending);
        var updatedDatabase = Substitute.For<CosmosDBSqlDatabaseThroughputSettingResource>();
        var updatedContainer = Substitute.For<CosmosDBSqlContainerThroughputSettingResource>();
        updatedDatabase.Data.Returns(write);
        updatedContainer.Data.Returns(write);
        var databaseOperation = Substitute.For<ArmOperation<CosmosDBSqlDatabaseThroughputSettingResource>>();
        var containerOperation = Substitute.For<ArmOperation<CosmosDBSqlContainerThroughputSettingResource>>();
        databaseOperation.Value.Returns(updatedDatabase);
        containerOperation.Value.Returns(updatedContainer);
        databaseSetting.CreateOrUpdateAsync(WaitUntil.Completed, Arg.Any<ThroughputSettingsUpdateData>(), Arg.Any<CancellationToken>()).Returns(databaseOperation);
        containerSetting.CreateOrUpdateAsync(WaitUntil.Completed, Arg.Any<ThroughputSettingsUpdateData>(), Arg.Any<CancellationToken>()).Returns(containerOperation);

        var id = new ResourceIdentifier("/subscriptions/s/resourceGroups/rg/providers/Microsoft.DocumentDB/databaseAccounts/a");
        var context = new ArmCosmosContext(Substitute.For<ArmClient>(), id, "s", "rg", "a", new Uri("https://a.documents.azure.com"), account);
        await AssertOutputAsync(new ConnectedState(Substitute.For<CosmosClient>(), context), isContainer, operation, expected);
    }

    private static ThroughputResponse CreateDataPlaneResponse(string? pending)
    {
        var response = Substitute.For<ThroughputResponse>();
        var headers = new Headers();
        if (pending is not null)
        {
            headers.Add("x-ms-offer-replace-pending", pending);
        }

        response.Headers.Returns(headers);
        response.Resource.Returns(ThroughputProperties.CreateManualThroughput(4000));
        return response;
    }

    private static ThroughputSettingData CreateArmData(string? pending)
    {
        var resource = pending is null ? new { throughput = 4000 } : (object)new { throughput = 4000, offerReplacePending = pending };
        var json = JsonSerializer.Serialize(new { properties = new { resource } });
        return ModelReaderWriter.Read<ThroughputSettingData>(BinaryData.FromString(json))!;
    }

    private static async Task AssertOutputAsync(ConnectedState connection, bool isContainer, string operation, bool? expected)
    {
        using var shell = ShellInterpreter.CreateInstance();
        shell.State = connection;
        var dryRun = operation == "dry-run";
        var command = new ThroughputCommand
        {
            Subcommand = operation == "show" ? "show" : "set",
            Ru = operation == "show" ? null : 4000,
            Database = "db",
            Container = isContainer ? "items" : null,
            DryRun = dryRun,
            Yes = true,
        };
        var result = await command.ExecuteAsync(shell, new CommandState(), "throughput", TestContext.Current.CancellationToken);

        result.OutputFormat = OutputFormat.JSon;
        using var cli = JsonDocument.Parse(result.GenerateOutputText());
        var mcpResult = McpResponseFactory.CreateSuccess(result, shell.State);
        using var mcp = JsonDocument.Parse(Assert.IsType<TextContentBlock>(Assert.Single(mcpResult.Content)).Text);
        AssertStatus(cli.RootElement);
        AssertStatus(mcp.RootElement.GetProperty("result"));

        void AssertStatus(JsonElement payload)
        {
            Assert.Equal(isContainer ? "container" : "database", payload.GetProperty("scope").GetString());
            if (dryRun)
            {
                Assert.False(payload.GetProperty("planned").TryGetProperty("isReplacePending", out _));
                payload = payload.GetProperty("current");
            }

            var value = payload.GetProperty("isReplacePending");
            JsonValueKind expectedKind;
            if (expected == true)
            {
                expectedKind = JsonValueKind.True;
            }
            else if (expected == false)
            {
                expectedKind = JsonValueKind.False;
            }
            else
            {
                expectedKind = JsonValueKind.Null;
            }

            Assert.Equal(expectedKind, value.ValueKind);
        }
    }
}
