//------------------------------------------------------------
// Copyright (c) Microsoft Corporation.  All rights reserved.
//------------------------------------------------------------

namespace Azure.Data.Cosmos.Shell.Commands;

using System.Diagnostics;
using System.Text.Json;
using Azure.Data.Cosmos.Shell.Mcp;
using Azure.Data.Cosmos.Shell.Parser;
using Azure.Data.Cosmos.Shell.Util;
using global::Azure.Data.Cosmos.Shell.Core;
using global::Azure.Data.Cosmos.Shell.States;

[CosmosCommand("mkcon")]
[CosmosExample("mkcon Products /categoryId", DescriptionKey = "command-mkcon-example-1")]
[CosmosExample("mkcon Orders /customerId,/orderId", DescriptionKey = "command-mkcon-example-2")]
[CosmosExample("mkcon Users /userId -unique_key=/email -scale=auto -ru=4000", DescriptionKey = "command-mkcon-example-3")]
[CosmosExample("mkcon Items /pk --database=TestDB", DescriptionKey = "command-mkcon-example-4")]
[CosmosExample("mkcon Logs /id --index_policy={\"indexingMode\":\"consistent\",\"includedPaths\":[{\"path\":\"/*\"}],\"excludedPaths\":[{\"path\":\"/\\\"_etag\\\"/?\"}]}", DescriptionKey = "command-mkcon-example-5")]
#pragma warning disable SA1118 // Parameter should not span multiple lines
[McpAnnotation(Description = @"
Supports hierarchical partition keys by specifying multiple partition key paths separated by commas.
For a single partition key use: /partitionKeyPath
For hierarchical partition keys use: /path1,/path2 or /path1,/path2,/path3
Each path must start with a forward slash (/).

Supports custom indexing policy via the --index_policy option as a JSON string.
The JSON format follows the Cosmos DB indexing policy schema.
Use the 'index' command to read or update the indexing policy of an existing container.
")]
#pragma warning restore SA1118 // Parameter should not span multiple lines
internal class MakeContainerCommand : CosmosCommand, IStateVisitor<CommandState, ShellInterpreter>
{
    [CosmosParameter("name")]
    public string? Name { get; init; }

    [CosmosParameter("partition_key", IsRequired = true, RequiredErrorKey = "command-mkcon-error_partition_key_empty")]
    public string? PartitionKey { get; init; }

    [CosmosParameter("unique_key", IsRequired = false)]
    public string? UniqueKey { get; init; }

    [CosmosOption("scale", "s")]
    public string? Scale { get; init; }

    [CosmosOption("ru")]
    public int? MaxRU { get; init; }

    [CosmosOption("database", "db")]
    public string? Database { get; init; }

    [CosmosOption("index_policy", "ip")]
    public string? IndexPolicy { get; init; }

    [CosmosOption(ContainerFullTextPolicyInput.OptionName)]
    public string? FullTextPolicyJson { get; init; }

    public async override Task<CommandState> ExecuteAsync(ShellInterpreter shell, CommandState commandState, string commandText, CancellationToken token)
    {
        return await shell.State.AcceptAsync(this, shell, token);
    }

    Task<CommandState> IStateVisitor<CommandState, ShellInterpreter>.VisitDisconnectedStateAsync(DisconnectedState state, ShellInterpreter shell, CancellationToken token)
    {
        throw new NotConnectedException("mkcon");
    }

    async Task<CommandState> IStateVisitor<CommandState, ShellInterpreter>.VisitConnectedStateAsync(ConnectedState state, ShellInterpreter shell, CancellationToken token)
    {
        if (!string.IsNullOrEmpty(this.Database))
        {
            return await this.CreateContainerInDatabaseAsync(state, shell, this.Database, token);
        }

        throw new NotInDatabaseException("mkcon");
    }

    public ContainerProperties CreateContainerProperties(Database db)
    {
        var keys = ParsePartitionKeyPaths(this.PartitionKey);

        if (keys.Count > 1)
        {
            var hpkProperties = new ContainerProperties(this.Name, keys);
            if (this.UniqueKey != null)
            {
                AddUniqueKeyPolicy(hpkProperties, this.UniqueKey);
            }

            return hpkProperties;
        }

        var cp = new ContainerProperties(this.Name, keys[0]);
        if (this.UniqueKey != null)
        {
            AddUniqueKeyPolicy(cp, this.UniqueKey);
        }

        return cp;
    }

    private static void AddUniqueKeyPolicy(ContainerProperties properties, string uniqueKey)
    {
        var key = new UniqueKey();
        foreach (var uk in uniqueKey.Split(",", StringSplitOptions.TrimEntries).Where(static path => !string.IsNullOrWhiteSpace(path)))
        {
            key.Paths.Add(uk);
        }

        properties.UniqueKeyPolicy.UniqueKeys.Add(key);
    }

    private static List<string> ParsePartitionKeyPaths(string? partitionKey)
    {
        var keys = (partitionKey ?? string.Empty).Split(",", StringSplitOptions.TrimEntries).ToList();
        if (string.IsNullOrEmpty(keys[0]))
        {
            throw CommandException.Usage("mkcon", MessageService.GetString("command-mkcon-error_partition_key_empty"));
        }

        if (keys.Any(key => !key.StartsWith("/")))
        {
            throw CommandException.Usage("mkcon", MessageService.GetString("command-mkcon-error_partition_key_slash"));
        }

        return keys;
    }

    async Task<CommandState> IStateVisitor<CommandState, ShellInterpreter>.VisitDatabaseStateAsync(DatabaseState state, ShellInterpreter shell, CancellationToken token)
    {
        if (!string.IsNullOrEmpty(this.Database) && !string.Equals(this.Database, state.DatabaseName, StringComparison.OrdinalIgnoreCase))
        {
            return await this.CreateContainerInDatabaseAsync(state, shell, this.Database, token);
        }

        return await this.CreateContainerInDatabaseAsync(state, shell, state.DatabaseName, token);
    }

    Task<CommandState> IStateVisitor<CommandState, ShellInterpreter>.VisitContainerStateAsync(ContainerState state, ShellInterpreter shell, CancellationToken token)
    {
        if (!string.IsNullOrEmpty(this.Database))
        {
            return ((IStateVisitor<CommandState, ShellInterpreter>)this).VisitDatabaseStateAsync(state, shell, token);
        }

        throw new CommandException("mkcon", MessageService.GetString("error-not_allowed_in_container"));
    }

    private async Task<CommandState> CreateContainerInDatabaseAsync(ConnectedState state, ShellInterpreter shell, string databaseName, CancellationToken token)
    {
        FullTextPolicy? fullTextPolicy = null;
        if (this.FullTextPolicyJson is not null)
        {
            try
            {
                fullTextPolicy = ContainerFullTextPolicyInput.Parse(this.FullTextPolicyJson);
            }
            catch (Exception ex) when (ex is JsonException or ArgumentException)
            {
                throw CommandException.Usage("mkcon", MessageService.GetArgsString("command-mkcon-error-invalid-full-text-policy", "detail", ex.Message), ex);
            }

            if (state.ArmContext is not null)
            {
                throw CommandException.Usage("mkcon", MessageService.GetString("command-mkcon-error-full-text-policy-arm"));
            }
        }

        // Validate database exists
        await ValidateDatabaseExistsAsync(state, databaseName, "mkcon", token);

        var partitionKeyPaths = this.GetPartitionKeyPaths();
        ResourceCreationResult creation;
        try
        {
            creation = await CosmosResourceFacade.CreateContainerAsync(
                state,
                databaseName,
                this.Name ?? string.Empty,
                partitionKeyPaths,
                this.UniqueKey,
                this.IndexPolicy,
                this.Scale,
                this.MaxRU,
                token,
                fullTextPolicy);
        }
        catch (InvalidIndexingPolicyJsonException ex)
        {
            throw CommandException.Usage("mkcon", MessageService.GetString("command-mkcon-error_invalid_index_policy"), ex);
        }
        catch (ServerlessThroughputNotSupportedException ex)
        {
            throw new CommandException("mkcon", MessageService.GetString("error-serverless_throughput_not_supported"), ex);
        }

        CosmosCompleteCommand.ClearContainers();
        var commandState = new CommandState();
        commandState.Result = new ShellJson(JsonSerializer.SerializeToElement(new
        {
            type = "container",
            id = creation.Id,
            created = creation.Created,
            outcome = creation.OutcomeName,
        }));
        var messageKey = creation.Outcome switch
        {
            ResourceCreationOutcome.Created => "command-mkcon-CreatedContainer",
            ResourceCreationOutcome.Existing => "command-mkcon-container_existing",
            ResourceCreationOutcome.CreatedOrUpdated => "command-mkcon-container_created_or_updated",
            _ => throw new UnreachableException(),
        };
        commandState.RenderUser = () => shell.Output.WriteLine(ShellMessageKind.Result, MessageService.GetString(messageKey, new Dictionary<string, object> { { "container", creation.Id } }));
        return commandState;
    }

    private IReadOnlyList<string> GetPartitionKeyPaths()
    {
        return ParsePartitionKeyPaths(this.PartitionKey);
    }
}