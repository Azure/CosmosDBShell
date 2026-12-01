// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation.  All rights reserved.
// ------------------------------------------------------------

namespace CosmosShell.Tests.CommandTests;

using System.Net;
using System.Text;
using System.Text.Json;
using Azure;
using Azure.Core;
using Azure.Data.Cosmos.Shell.Commands;
using Azure.Data.Cosmos.Shell.Core;
using Azure.Data.Cosmos.Shell.Mcp;
using Azure.Data.Cosmos.Shell.Parser;
using Azure.Data.Cosmos.Shell.States;
using Azure.Data.Cosmos.Shell.Util;
using Azure.ResourceManager;
using Azure.ResourceManager.CosmosDB;
using Microsoft.Azure.Cosmos;
using ModelContextProtocol.Protocol;
using NSubstitute;

/// <summary>
/// Offline unit tests for <see cref="InfoCommand"/>. These cover the
/// not-connected branch plus the pure helper methods that parse resource-usage
/// headers, build partition key projections, and format sizes. Statistics that
/// require a live account are exercised by the emulator integration tests.
/// </summary>
public class InfoCommandTests
{
    private const string GroupedUniqueKeys = """{"uniqueKeys":[{"paths":["/sku"]},{"paths":["/supplierId","/supplierProductCode"]}]}""";
    private const string EmptyUniqueKeys = """{"uniqueKeys":[]}""";
    private const string MissingConstraintPaths = """{"uniqueKeys":[{"paths":["/sku"]},{}]}""";
    private const string EmptyConstraintPaths = """{"uniqueKeys":[{"paths":["/sku"]},{"paths":[]}]}""";

    [Theory]
    [InlineData(false, GroupedUniqueKeys)]
    [InlineData(false, EmptyUniqueKeys)]
    [InlineData(false, null)]
    [InlineData(false, "{}")]
    [InlineData(false, MissingConstraintPaths)]
    [InlineData(false, EmptyConstraintPaths)]
    [InlineData(true, GroupedUniqueKeys)]
    [InlineData(true, EmptyUniqueKeys)]
    [InlineData(true, null)]
    [InlineData(true, "{}")]
    [InlineData(true, MissingConstraintPaths)]
    [InlineData(true, EmptyConstraintPaths)]
    public async Task Info_ProjectsObservedUniqueKeyPolicyToCliAndMcp(bool useArm, string? policy)
    {
        const string databaseName = "shop";
        const string containerName = "products";
        var client = Substitute.For<CosmosClient>();
        var database = Substitute.For<Database>();
        var container = Substitute.For<Container>();
        client.GetDatabase(databaseName).Returns(database);
        database.GetContainer(containerName).Returns(container);
        var databaseRead = Substitute.For<DatabaseResponse>();
        databaseRead.StatusCode.Returns(HttpStatusCode.OK);
        database.ReadAsync(cancellationToken: Arg.Any<CancellationToken>()).Returns(databaseRead);
        var containerRead = Substitute.For<ContainerResponse>();
        containerRead.StatusCode.Returns(HttpStatusCode.OK);
        containerRead.Headers.Returns(new Headers { ["x-ms-resource-usage"] = "documentsCount=42" });
        container.ReadContainerAsync(Arg.Any<ContainerRequestOptions>(), Arg.Any<CancellationToken>()).Returns(containerRead);

        var resource = """{"id":"products","partitionKey":{"paths":["/tenant"],"kind":"Hash"},"analyticalStorageTtl":3600""";
        resource += policy is null ? "}" : $",\"uniqueKeyPolicy\":{policy}}}";
        ArmCosmosContext? context = null;
        if (useArm)
        {
            var account = Substitute.For<CosmosDBAccountResource>();
            var databases = Substitute.For<CosmosDBSqlDatabaseCollection>();
            var armDatabase = Substitute.For<CosmosDBSqlDatabaseResource>();
            var containers = Substitute.For<CosmosDBSqlContainerCollection>();
            var armContainer = Substitute.For<CosmosDBSqlContainerResource>();
            account.GetCosmosDBSqlDatabases().Returns(databases);
            databases.GetIfExistsAsync(databaseName, Arg.Any<CancellationToken>())
                .Returns((NullableResponse<CosmosDBSqlDatabaseResource>)Response.FromValue(armDatabase, Substitute.For<Response>()));
            armDatabase.GetCosmosDBSqlContainers().Returns(containers);
            containers.GetIfExistsAsync(containerName, Arg.Any<CancellationToken>())
                .Returns((NullableResponse<CosmosDBSqlContainerResource>)Response.FromValue(armContainer, Substitute.For<Response>()));
            armContainer.Data.Returns(CosmosArmResourceProvider.ReadArmModel<CosmosDBSqlContainerData>(
                """{"properties":{"resource":""" + resource + "}}"));
            var throughput = Substitute.For<CosmosDBSqlContainerThroughputSettingResource>();
            throughput.GetAsync(Arg.Any<CancellationToken>())
                .Returns(Task.FromException<Azure.Response<CosmosDBSqlContainerThroughputSettingResource>>(new RequestFailedException(404, "No dedicated throughput")));
            armContainer.GetCosmosDBSqlContainerThroughputSetting().Returns(throughput);
            var id = new ResourceIdentifier("/subscriptions/s/resourceGroups/rg/providers/Microsoft.DocumentDB/databaseAccounts/a");
            context = new ArmCosmosContext(Substitute.For<ArmClient>(), id, "s", "rg", "a", new Uri("https://a.documents.azure.com"), account);
        }
        else
        {
            container.ReadContainerStreamAsync(cancellationToken: Arg.Any<CancellationToken>())
                .Returns(_ => new ResponseMessage(HttpStatusCode.OK) { Content = new MemoryStream(Encoding.UTF8.GetBytes(resource)) });
            container.ReadThroughputAsync(Arg.Any<Microsoft.Azure.Cosmos.RequestOptions>(), Arg.Any<CancellationToken>())
                .Returns(Task.FromException<ThroughputResponse>(ScriptMocks.NotFound()));
        }

        using var shell = ShellInterpreter.CreateInstance();
        shell.State = new ConnectedState(client, context);
        var command = new InfoCommand { Database = databaseName, Container = containerName, Format = "json" };
        var result = await command.ExecuteAsync(shell, new CommandState(), "info", TestContext.Current.CancellationToken);

        using var cli = JsonDocument.Parse(result.GenerateOutputText());
        var mcpResult = McpResponseFactory.CreateSuccess(result, shell.State);
        using var mcp = JsonDocument.Parse(Assert.IsType<TextContentBlock>(Assert.Single(mcpResult.Content)).Text);
        AssertPolicy(cli.RootElement);
        AssertPolicy(mcp.RootElement.GetProperty("result"));

        void AssertPolicy(JsonElement output)
        {
            Assert.Equal(containerName, output.GetProperty("id").GetString());
            Assert.Equal("/tenant", Assert.Single(output.GetProperty("partitionKey").EnumerateArray()).GetString());
            Assert.Equal(3600, output.GetProperty("analyticalTTL").GetInt64());
            Assert.Equal(42, output.GetProperty("documentCount").GetInt64());
            var actual = output.GetProperty("uniqueKeyPolicy");
            if (policy is null or "{}" or MissingConstraintPaths or EmptyConstraintPaths)
            {
                Assert.Equal(JsonValueKind.Null, actual.ValueKind);
            }
            else
            {
                using var expected = JsonDocument.Parse(policy);
                Assert.True(JsonElement.DeepEquals(expected.RootElement, actual));
            }
        }
    }

    [Fact]
    public async Task ContainerSettings_FailedReadIsNotReportedAsAnEmptyPolicy()
    {
        var client = Substitute.For<CosmosClient>();
        var database = Substitute.For<Database>();
        var container = Substitute.For<Container>();
        client.GetDatabase("shop").Returns(database);
        database.GetContainer("products").Returns(container);
        container.ReadContainerStreamAsync(cancellationToken: Arg.Any<CancellationToken>())
            .Returns(_ => new ResponseMessage(HttpStatusCode.Forbidden));
        var operations = new DataPlaneCosmosResourceOperations(client);

        var exception = await Assert.ThrowsAsync<CosmosException>(() =>
            operations.GetContainerSettingsAsync("shop", "products", TestContext.Current.CancellationToken));

        Assert.Equal(HttpStatusCode.Forbidden, exception.StatusCode);
    }

    [Fact]
    public async Task Info_Disconnected_ThrowsNotConnected()
    {
        using var shell = ShellInterpreter.CreateInstance();
        shell.State = new DisconnectedState();
        var command = new InfoCommand();

        await Assert.ThrowsAsync<NotConnectedException>(
            () => command.ExecuteAsync(shell, new CommandState(), "info", CancellationToken.None));
    }

    [Fact]
    public async Task Info_ContainerWithoutDatabase_ThrowsCommandException()
    {
        using var shell = ShellInterpreter.CreateInstance();
        shell.State = new ConnectedState(CreateTestClient());
        var command = new InfoCommand { Container = "Products" };

        var exception = await Assert.ThrowsAsync<CommandException>(
            () => command.ExecuteAsync(shell, new CommandState(), "info --container=Products", CancellationToken.None));

        Assert.Contains(MessageService.GetString("command-info-error-container-without-database"), exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Info_PartitionsWithoutContainer_ThrowsCommandException()
    {
        using var shell = ShellInterpreter.CreateInstance();
        shell.State = new DatabaseState("TestDatabase", CreateTestClient());
        var command = new InfoCommand { Partitions = true };

        var exception = await Assert.ThrowsAsync<CommandException>(
            () => command.ExecuteAsync(shell, new CommandState(), "info --partitions", CancellationToken.None));

        Assert.Contains(MessageService.GetString("command-info-error-partitions-requires-container"), exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Info_InvalidFormat_ThrowsCommandException()
    {
        using var shell = ShellInterpreter.CreateInstance();
        shell.State = new ConnectedState(CreateTestClient());
        var command = new InfoCommand { Format = "xml" };

        var exception = await Assert.ThrowsAsync<CommandException>(
            () => command.ExecuteAsync(shell, new CommandState(), "info --format xml", CancellationToken.None));

        Assert.Equal(
            MessageService.GetArgsString("command-info-error-invalid-format", "format", "xml"),
            exception.Message);
    }

    [Fact]
    public void ParseResourceUsage_ExtractsCountAndSizes()
    {
        var usage = InfoCommand.ParseResourceUsage("documentsCount=42;documentsSize=128;collectionSize=160");

        Assert.Equal(42, usage.DocumentCount);
        Assert.Equal(128, usage.DataSizeKb);
        Assert.Equal(160, usage.TotalSizeKb);
        Assert.Equal(32, usage.IndexSizeKb);
    }

    [Fact]
    public void ParseResourceUsage_NullOrEmpty_ReturnsNulls()
    {
        var usage = InfoCommand.ParseResourceUsage(null);

        Assert.Null(usage.DocumentCount);
        Assert.Null(usage.DataSizeKb);
        Assert.Null(usage.TotalSizeKb);
        Assert.Null(usage.IndexSizeKb);
    }

    [Fact]
    public void ParseResourceUsage_IgnoresUnknownAndMalformedSegments()
    {
        var usage = InfoCommand.ParseResourceUsage("functions=5;documentsCount=7;garbage;collectionSize=notanumber");

        Assert.Equal(7, usage.DocumentCount);
        Assert.Null(usage.DataSizeKb);
        Assert.Null(usage.TotalSizeKb);
    }

    [Fact]
    public void IndexSize_IsClampedToZero_WhenDataExceedsTotal()
    {
        var usage = InfoCommand.ParseResourceUsage("documentsSize=200;collectionSize=120");

        Assert.Equal(0, usage.IndexSizeKb);
    }

    [Theory]
    [InlineData("/category", "c[\"category\"]")]
    [InlineData("/tenant/region", "c[\"tenant\"][\"region\"]")]
    [InlineData("category", "c[\"category\"]")]
    public void BuildPartitionKeyPathExpression_BuildsAccessor(string path, string expected)
    {
        Assert.Equal(expected, InfoCommand.BuildPartitionKeyPathExpression(path));
    }

    [Theory]
    [InlineData(512, "512 KB")]
    [InlineData(1024, "1 MB")]
    [InlineData(1536, "1.5 MB")]
    [InlineData(1048576, "1 GB")]
    public void FormatSize_RendersHumanReadable(long kilobytes, string expected)
    {
        Assert.Equal(expected, InfoCommand.FormatSize(kilobytes));
    }

    [Fact]
    public void FormatSize_Null_ReturnsNotAvailable()
    {
        Assert.Equal(MessageService.GetString("command-stats-na"), InfoCommand.FormatSize(null));
    }

    [Fact]
    public void SessionRequestCharge_AccumulatesObservedCharges()
    {
        using var shell = ShellInterpreter.CreateInstance();

        shell.RecordRequestCharge(new CommandState { RequestCharge = 1.25 });
        shell.RecordRequestCharge(new CommandState());
        shell.RecordRequestCharge(new CommandState { RequestCharge = 0 });
        shell.RecordRequestCharge(new ErrorCommandState(new InvalidOperationException()) { RequestCharge = 2.5 });

        Assert.Equal(3.75, shell.SessionRequestCharge);
        Assert.Equal(2, shell.SessionChargedOperationCount);
    }

    [Fact]
    public void Connect_ResetsSessionRequestCharge()
    {
        using var shell = ShellInterpreter.CreateInstance();
        shell.RecordRequestCharge(new CommandState { RequestCharge = 4.5 });

        shell.Connect(CreateTestClient(), credentialTypeOverride: "AccountKey");

        Assert.Equal(0, shell.SessionRequestCharge);
        Assert.Equal(0, shell.SessionChargedOperationCount);
    }

    [Fact]
    public void Disconnect_DoesNotResetSessionRequestCharge()
    {
        using var shell = ShellInterpreter.CreateInstance();
        shell.Connect(CreateTestClient(), credentialTypeOverride: "AccountKey");
        shell.RecordRequestCharge(new CommandState { RequestCharge = 4.5 });

        shell.Disconnect();

        Assert.Equal(4.5, shell.SessionRequestCharge);
        Assert.Equal(1, shell.SessionChargedOperationCount);
    }

    [Fact]
    public void AddSessionUsage_AddsCurrentChargeToStructuredResult()
    {
        using var shell = ShellInterpreter.CreateInstance();
        shell.RecordRequestCharge(new CommandState { RequestCharge = 3.75 });
        var result = new Dictionary<string, object?>();

        InfoCommand.AddSessionUsage(shell, result, renderOutput: false);

        var json = JsonSerializer.SerializeToElement(result);
        Assert.Equal(3.75, json.GetProperty("session").GetProperty("requestCharge").GetDouble());
        Assert.Equal(1, json.GetProperty("session").GetProperty("chargedOperationCount").GetInt64());
    }

    [Fact]
    public void AddSessionUsage_IncludesCurrentCommandCharge()
    {
        using var shell = ShellInterpreter.CreateInstance();
        shell.RecordRequestCharge(new CommandState { RequestCharge = 3.75 });
        using var scope = RequestChargeContext.Begin();
        RequestChargeContext.Record(1.25);
        var result = new Dictionary<string, object?>();

        InfoCommand.AddSessionUsage(shell, result, renderOutput: false);

        var json = JsonSerializer.SerializeToElement(result);
        Assert.Equal(5, json.GetProperty("session").GetProperty("requestCharge").GetDouble());
        Assert.Equal(2, json.GetProperty("session").GetProperty("chargedOperationCount").GetInt64());
    }

    [Fact]
    public void AddSessionUsage_IncludesConfiguredMaximum()
    {
        using var shell = ShellInterpreter.CreateInstance();
        shell.SetVariable("sessionRequestChargeWarningThreshold", new ShellDecimal(25.5));
        var result = new Dictionary<string, object?>();

        InfoCommand.AddSessionUsage(shell, result, renderOutput: false);

        var session = JsonSerializer.SerializeToElement(result).GetProperty("session");
        Assert.Equal(25.5, session.GetProperty("requestChargeWarningThreshold").GetDouble());
    }

    [Fact]
    public void RecordRequestCharge_IgnoresPriorConnectionGeneration()
    {
        using var shell = ShellInterpreter.CreateInstance();
        var generation = shell.SessionRequestChargeGeneration;
        shell.Connect(CreateTestClient(), credentialTypeOverride: "AccountKey");

        shell.RecordRequestCharge(new CommandState { RequestCharge = 8 }, generation);

        Assert.Equal(0, shell.SessionRequestCharge);
        Assert.Equal(0, shell.SessionChargedOperationCount);
    }

    [Theory]
    [InlineData("table")]
    [InlineData("tbl")]
    public void ShouldRenderTables_TableFormatWithRedirect_YieldsToPrintState(string format)
    {
        using var shell = ShellInterpreter.CreateInstance();
        shell.StdOutRedirect = "out.txt";
        var commandState = new CommandState();

        var render = InfoCommand.ShouldRenderTables(format, shell, commandState);

        Assert.False(render);
        Assert.Equal(OutputFormat.Table, commandState.OutputFormat);
    }

    [Theory]
    [InlineData("table")]
    [InlineData("tbl")]
    public void ShouldRenderTables_TableFormatWithoutRedirect_RendersTables(string format)
    {
        using var shell = ShellInterpreter.CreateInstance();
        shell.StdOutRedirect = null;
        var commandState = new CommandState();

        var render = InfoCommand.ShouldRenderTables(format, shell, commandState);

        Assert.True(render);
        Assert.Equal(OutputFormat.User, commandState.OutputFormat);
    }

    private static CosmosClient CreateTestClient()
    {
        var connectionString = ParsedDocDBConnectionString.BuildEmulatorConnectionString("https://localhost:8081/");
        return new CosmosClient(connectionString);
    }
}
