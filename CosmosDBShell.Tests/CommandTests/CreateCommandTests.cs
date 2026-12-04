// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation.  All rights reserved.
// ------------------------------------------------------------

namespace CosmosShell.Tests.CommandTests;

using Azure.Data.Cosmos;
using Azure.Data.Cosmos.Shell.Commands;
using Azure.Data.Cosmos.Shell.Core;
using Azure.Data.Cosmos.Shell.Parser;
using Azure.Data.Cosmos.Shell.States;

public class CreateCommandTests
{
    private const string UniqueKeyPolicy = """{"uniqueKeys":[{"paths":["/sku"]}]}""";

    [Theory]
    [InlineData("item", """{"id":"product"}""", UniqueKeyPolicy)]
    [InlineData("item", """{"id":"product"}""", "")]
    [InlineData("i", """{"id":"product"}""", UniqueKeyPolicy)]
    [InlineData("i", """{"id":"product"}""", "")]
    [InlineData("database", "ExampleShop", UniqueKeyPolicy)]
    [InlineData("database", "ExampleShop", "")]
    [InlineData("db", "ExampleShop", UniqueKeyPolicy)]
    [InlineData("db", "ExampleShop", "")]
    public async Task Create_NonContainerWithUniqueKeyPolicy_ThrowsUsageErrorBeforeConnecting(
        string target, string name, string policy)
    {
        using var shell = ShellInterpreter.CreateInstance();
        var parser = new StatementParser($"create {target} '{name}' --unique_key_policy='{policy}'");
        var statement = Assert.Single(parser.ParseStatements());

        var exception = await Assert.ThrowsAsync<CommandException>(
            () => statement.RunAsync(shell, new CommandState(), TestContext.Current.CancellationToken));

        Assert.True(exception.IsUsageError);
        Assert.Equal("create", exception.Command);
        Assert.Contains("The --unique_key_policy option is only valid for `create container`", exception.Message);
    }

    [Fact]
    public async Task MkCon_PositionalPartitionKeyMissing_UsesCustomErrorMessage()
    {
        using var shell = ShellInterpreter.CreateInstance();
        var parser = new StatementParser("mkcon Products");
        var statements = parser.ParseStatements();
        var statement = Assert.Single(statements);

        var exception = await Assert.ThrowsAsync<CommandException>(
            () => statement.RunAsync(shell, new CommandState(), CancellationToken.None));

        Assert.DoesNotContain("Missing required parameter", exception.Message);
        Assert.Contains("mkcon name /pk", exception.Message);
    }

    [Fact]
    public async Task CreateContainer_MissingPartitionKey_MessageIncludesExampleAndDocs()
    {
        using var shell = ShellInterpreter.CreateInstance();
        var command = new CreateCommand
        {
            Item = "container",
            Name = "Products",
        };

        var exception = await Assert.ThrowsAsync<CommandException>(() => command.ExecuteAsync(shell, new CommandState(), string.Empty, CancellationToken.None));

        Assert.Contains("/pk", exception.Message);
        Assert.Contains("create container name /pk", exception.Message);
        Assert.Contains("https://github.com/Azure/CosmosDBShell/blob/main/docs/commands.md#create", exception.Message);
    }

    [Fact]
    public void MkCon_EmptyPartitionKey_MessageIncludesExampleAndDocs()
    {
        var command = new MakeContainerCommand
        {
            Name = "Products",
            PartitionKey = string.Empty,
        };

        var exception = Assert.Throws<CommandException>(() => command.CreateContainerProperties(null!));

        Assert.Contains("mkcon name /pk", exception.Message);
    }

    [Fact]
    public void MkCon_PartitionKeyWithoutSlash_MessageIncludesExampleAndDocs()
    {
        var command = new MakeContainerCommand
        {
            Name = "Products",
            PartitionKey = "pk",
        };

        var exception = Assert.Throws<CommandException>(() => command.CreateContainerProperties(null!));

        Assert.Contains("must start with a forward slash", exception.Message);
        Assert.Contains("mkcon name /pk", exception.Message);
    }

    [Fact]
    public async Task CreateContainer_WithForce_ThrowsForceOnlyForItems()
    {
        using var shell = ShellInterpreter.CreateInstance();
        var command = new CreateCommand
        {
            Item = "container",
            Name = "Products",
            PartitionKey = "/pk",
            Force = true,
        };

        var exception = await Assert.ThrowsAsync<CommandException>(
            () => command.ExecuteAsync(shell, new CommandState(), string.Empty, CancellationToken.None));

        Assert.Equal("create", exception.Command);
        Assert.Contains("--force/--upsert", exception.Message);
        Assert.Contains("create item", exception.Message);
    }

    [Fact]
    public async Task CreateDatabase_WithForce_ThrowsForceOnlyForItems()
    {
        using var shell = ShellInterpreter.CreateInstance();
        var command = new CreateCommand
        {
            Item = "database",
            Name = "MyDb",
            Force = true,
        };

        var exception = await Assert.ThrowsAsync<CommandException>(
            () => command.ExecuteAsync(shell, new CommandState(), string.Empty, CancellationToken.None));

        Assert.Equal("create", exception.Command);
        Assert.Contains("--force/--upsert", exception.Message);
    }
}