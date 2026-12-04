//------------------------------------------------------------
// Copyright (c) Microsoft Corporation.  All rights reserved.
//------------------------------------------------------------

namespace Azure.Data.Cosmos.Shell.Commands;

using System.Text.Json;
using Azure.Data.Cosmos.Shell.Mcp;
using Azure.Data.Cosmos.Shell.Parser;
using Azure.Data.Cosmos.Shell.Util;
using global::Azure.Data.Cosmos.Shell.Core;
using global::Azure.Data.Cosmos.Shell.States;
using Spectre.Console;

[CosmosCommand("rmdb")]
[CosmosExample("rmdb TestDatabase", DescriptionKey = "command-rmdb-example-1")]
[CosmosExample("rmdb OldDB true", DescriptionKey = "command-rmdb-example-2")]
[CosmosExample("rmdb TestDatabase --dry-run", DescriptionKey = "command-rmdb-example-3")]
[McpAnnotation(Title = "Remove Database", Restricted = true, Destructive = true, Confirmable = true)]
internal class RmDbCommand : CosmosCommand, IStateVisitor<ExitCode, ShellInterpreter>
{
    [CosmosParameter("name", ParameterType = ParameterType.Database)]
    public string? Name { get; init; }

    [CosmosParameter("force", IsRequired = false, ParameterType = ParameterType.Database)]
    public bool? Force { get; init; }

    [CosmosOption("dry-run")]
    public bool? DryRun { get; init; }

    internal CommandState? Outcome { get; set; }

    public async override Task<CommandState> ExecuteAsync(ShellInterpreter shell, CommandState commandState, string commandText, CancellationToken token)
    {
        this.Outcome = commandState;
        await shell.State.AcceptAsync(this, shell, token);
        return commandState;
    }

    Task<ExitCode> IStateVisitor<ExitCode, ShellInterpreter>.VisitDisconnectedStateAsync(DisconnectedState state, ShellInterpreter data, CancellationToken token)
    {
        throw new NotConnectedException("rmdb");
    }

    async Task<ExitCode> IStateVisitor<ExitCode, ShellInterpreter>.VisitConnectedStateAsync(ConnectedState state, ShellInterpreter shell, CancellationToken token)
    {
        return await this.RemoveDatabaseAsync(state, shell, token);
    }

    async Task<ExitCode> IStateVisitor<ExitCode, ShellInterpreter>.VisitDatabaseStateAsync(DatabaseState state, ShellInterpreter shell, CancellationToken token)
    {
        return await this.RemoveDatabaseAsync(state, shell, token);
    }

    Task<ExitCode> IStateVisitor<ExitCode, ShellInterpreter>.VisitContainerStateAsync(ContainerState state, ShellInterpreter shell, CancellationToken token)
    {
        throw new CommandException("rmdb", MessageService.GetString("command-rmdb-error-not_allowed_in_container"));
    }

    internal static void UpdateStateAfterDelete(ShellInterpreter shell, CosmosClient client, ArmCosmosContext? armContext, string deletedDatabaseName)
    {
        if (shell.State is DatabaseState databaseState && databaseState.DatabaseName == deletedDatabaseName)
        {
            var connectedState = new ConnectedState(client, armContext);
            shell.State = connectedState;

            CosmosCompleteCommand.ClearContainers();
        }
    }

    internal static void UpdateStateAfterDelete(ShellInterpreter shell, CosmosClient client, string deletedDatabaseName)
    {
        UpdateStateAfterDelete(shell, client, null, deletedDatabaseName);
    }

    private async Task<ExitCode> RemoveDatabaseAsync(ConnectedState state, ShellInterpreter shell, CancellationToken token)
    {
        await foreach (var databaseName in EnumerateDatabaseNamesAsync(state, "rmdb", token))
        {
            if (token.IsCancellationRequested)
            {
                return -1;
            }

            if (databaseName == this.Name)
            {
                if (this.DryRun == true)
                {
                    this.SetOutcome(
                        JsonSerializer.SerializeToElement(new { type = "database", id = databaseName, deleted = false, dryRun = true }),
                        () => ShellInterpreter.Instance.Output.MarkupLine(ShellMessageKind.Result, MessageService.GetString("command-rmdb-dry-run-plan", new Dictionary<string, object> { { "db", Markup.Escape(databaseName) } })));
                    return 0;
                }

                if (this.Force is true
                    || ReferenceEquals(this.Outcome?.McpApprovedCommand, this)
                    || ShellInterpreter.Confirm("command-rmdb-confirm_db_deletion", shell))
                {
                    await CosmosResourceFacade.DeleteDatabaseAsync(state, databaseName, token);
                    UpdateStateAfterDelete(shell, state.Client, state.ArmContext, databaseName);
                    CosmosCompleteCommand.ClearDatabases();
                    this.SetOutcome(
                        JsonSerializer.SerializeToElement(new { type = "database", id = databaseName, deleted = true, dryRun = false }),
                        () => ShellInterpreter.Instance.Output.MarkupLine(ShellMessageKind.Result, MessageService.GetString("command-rmdb-deleted_db", new Dictionary<string, object> { { "db", Markup.Escape(databaseName) } })));
                }
                else
                {
                    this.SetOutcome(
                        JsonSerializer.SerializeToElement(new { type = "database", id = databaseName, deleted = false, dryRun = false }),
                        () => { });
                }

                return 0;
            }
        }

        throw new CommandException("rmdb", MessageService.GetString("command-rmdb-error-database_not_found", new Dictionary<string, object> { { "db", this.Name ?? string.Empty } }));
    }

    private void SetOutcome(JsonElement payload, Action render)
    {
        var outcome = this.Outcome;
        if (outcome is null)
        {
            return;
        }

        outcome.Result = new ShellJson(payload);
        outcome.RenderUser = render;
    }
}
