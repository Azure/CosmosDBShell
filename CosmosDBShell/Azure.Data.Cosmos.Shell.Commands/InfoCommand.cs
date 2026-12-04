//------------------------------------------------------------
// Copyright (c) Microsoft Corporation.  All rights reserved.
//------------------------------------------------------------

namespace Azure.Data.Cosmos.Shell.Commands;

using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Azure.Data.Cosmos.Shell.Parser;
using Azure.Data.Cosmos.Shell.Util;
using global::Azure.Data.Cosmos.Shell.Core;
using global::Azure.Data.Cosmos.Shell.States;
using Spectre.Console;

[CosmosCommand("info")]
[CosmosExample("info", DescriptionKey = "command-info-example-1")]
[CosmosExample("info --database=MyDB --container=Products", DescriptionKey = "command-info-example-2")]
[CosmosExample("info --partitions", DescriptionKey = "command-info-example-3")]
[CosmosExample("info --detailed", DescriptionKey = "command-info-example-4")]
internal class InfoCommand : CosmosCommand
{
    private const string ResourceUsageHeader = "x-ms-resource-usage";
    private const int TopPartitionKeyLimit = 10;

    private static readonly Regex PrincipalIdRegex = new("Request for (.*) is blocked because principal \\[(.*)\\] does not have required RBAC permissions to perform action \\[(.*)\\]");

    [CosmosOption("database", "db")]
    public string? Database { get; init; }

    [CosmosOption("container", "con")]
    public string? Container { get; init; }

    [CosmosOption("partitions", "p")]
    public bool Partitions { get; init; }

    [CosmosOption("detailed", "d")]
    public bool Detailed { get; init; }

    [CosmosOption("format", "f")]
    public string? Format { get; init; }

    public async override Task<CommandState> ExecuteAsync(ShellInterpreter shell, CommandState commandState, string commandText, CancellationToken token)
    {
        if (shell.State is not ConnectedState connectedState)
        {
            throw new NotConnectedException("info");
        }

        bool renderOutput = ShouldRenderTables(this.Format, shell, commandState);

        // Resolve database and container from options and current state
        string? databaseName = this.Database;
        string? containerName = this.Container;

        if (shell.State is ContainerState cs)
        {
            databaseName ??= cs.DatabaseName;
            containerName ??= cs.ContainerName;
        }
        else if (shell.State is DatabaseState ds)
        {
            databaseName ??= ds.DatabaseName;
        }

        // Fail fast on option combinations that would otherwise be silently ignored
        // by falling back to a broader scope.
        if (!string.IsNullOrEmpty(containerName) && string.IsNullOrEmpty(databaseName))
        {
            throw CommandException.Usage("info", MessageService.GetString("command-info-error-container-without-database"));
        }

        if (this.Partitions && string.IsNullOrEmpty(containerName))
        {
            throw CommandException.Usage("info", MessageService.GetString("command-info-error-partitions-requires-container"));
        }

        try
        {
            // If both database and container are resolved, show container settings
            if (!string.IsNullOrEmpty(databaseName) && !string.IsNullOrEmpty(containerName))
            {
                return await this.ShowContainerSettingsAsync(shell, connectedState, databaseName, containerName, commandState, renderOutput, token);
            }

            // If only a database is resolved, show database settings
            if (!string.IsNullOrEmpty(databaseName))
            {
                return await this.ShowDatabaseSettingsAsync(shell, connectedState, databaseName, commandState, renderOutput, token);
            }

            // Otherwise show account overview
            return await this.PrintOverviewAsync(shell, connectedState, commandState, renderOutput, token);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            if (TryGetPrincipalIdFromRbacException(e, out var id, out var request, out var permission))
            {
                if (renderOutput)
                {
                    AskForRBacPermissions(id ?? string.Empty, request ?? string.Empty, permission ?? string.Empty);
                    commandState.Result = null;
                    commandState.RenderUser = () => { };
                    return commandState;
                }

                throw new CommandException(
                    "info",
                    MessageService.GetArgsString("command-settings-rbac-error", "id", id ?? string.Empty, "request", request ?? string.Empty, "permission", permission ?? string.Empty));
            }

            throw new CommandException("info", e);
        }
    }

    internal static bool ShouldRenderTables(string? format, ShellInterpreter shell, CommandState commandState)
    {
        var redirected = !string.IsNullOrEmpty(shell.StdOutRedirect);

        OutputFormat effective;
        if (string.IsNullOrWhiteSpace(format))
        {
            // No local -f: inherit the session default. Leave the state's format unset so
            // ShellInterpreter.PrintState applies DefaultOutputFormat centrally (honoring a
            // global -o). This is the single vocabulary/parser shared with the shell.
            effective = shell.DefaultOutputFormat;
        }
        else if (OutputFormats.TryParse(format, out var parsed))
        {
            effective = parsed;
        }
        else
        {
            throw CommandException.Usage(
                "info",
                MessageService.GetArgsString("command-info-error-invalid-format", "format", format));
        }

        // The rich Spectre tables are drawn only for an interactive, human-facing view: the
        // default/user view or an explicit table request. Redirection, --quiet, and the
        // structured formats (json, csv) fall through to CommandState.GenerateOutputText().
        var interactive = !redirected
            && !shell.IsMachineMode
            && (effective == OutputFormat.User || effective == OutputFormat.Table);

        if (interactive)
        {
            commandState.OutputFormat = OutputFormat.User;
            return true;
        }

        // Non-interactive: honor an explicit local format; otherwise defer to the session
        // default already applied by PrintState.
        if (!string.IsNullOrWhiteSpace(format))
        {
            commandState.OutputFormat = effective;
        }

        return false;
    }

    private static bool TryGetPrincipalIdFromRbacException(Exception e, out string? principalId, out string? request, out string? permission)
    {
        return TryGetPrincipalIdFromRbacMessage(e.Message, out principalId, out request, out permission);
    }

    private static bool TryGetPrincipalIdFromRbacMessage(string? message, out string? principalId, out string? request, out string? permission)
    {
        if (!string.IsNullOrEmpty(message))
        {
            var match = PrincipalIdRegex.Match(message);
            if (match.Success)
            {
                request = match.Groups[1].Value;
                principalId = match.Groups[2].Value;
                permission = match.Groups[3].Value;
                return true;
            }
        }

        request = null;
        principalId = null;
        permission = null;
        return false;
    }

    private static void AskForRBacPermissions(string principalId, string request, string permission, string indent = "")
    {
        var message = MessageService.GetArgsString("command-settings-rbac-error", "id", principalId, "request", request, "permission", permission);
        var lines = message.Replace("\r\n", "\n").Split('\n');

        for (int i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            if (i == 0)
            {
                ShellInterpreter.Instance.Output.Markup(ShellMessageKind.Error, indent + Theme.FormatError(MessageService.GetString("error")) + " ");
                ShellInterpreter.Instance.Output.WriteLine(ShellMessageKind.Error, line);
            }
            else if (line.Length == 0)
            {
                ShellInterpreter.Instance.Output.WriteLine(ShellMessageKind.Error);
            }
            else
            {
                ShellInterpreter.Instance.Output.Markup(ShellMessageKind.Error, indent);
                ShellInterpreter.Instance.Output.WriteLine(ShellMessageKind.Error, line);
            }
        }
    }

    private static async Task WriteAccountDatabaseBreakdownAsync(ConnectedState state, IReadOnlyList<string> databaseNames, Dictionary<string, object?> mcpTable, bool renderOutput, CancellationToken token)
    {
        if (renderOutput)
        {
            ShellInterpreter.Instance.Output.MarkupLine(ShellMessageKind.Result, Theme.FormatSectionHeader(MessageService.GetString("command-stats-account-databases-heading")));
            ShellInterpreter.Instance.Output.Markup(ShellMessageKind.Result, "\t");
            ShellInterpreter.Instance.Output.MarkupLine(ShellMessageKind.Result, Theme.FormatMuted(MessageService.GetString("command-stats-account-detailed-cost-note")));
        }

        long totalContainers = 0;
        long totalDocuments = 0;
        long totalSizeKb = 0;
        var rows = new List<(string Name, int ContainerCount, long DocumentCount, long SizeKb)>();
        var perDatabase = new List<Dictionary<string, object?>>(databaseNames.Count);

        foreach (var databaseName in databaseNames)
        {
            var database = state.Client.GetDatabase(databaseName);
            int containerCount = 0;
            long documents = 0;
            long sizeKb = 0;

            await foreach (var containerName in EnumerateContainerNamesAsync(state, databaseName, "info", token))
            {
                containerCount++;
                var usage = await ReadContainerUsageAsync(database.GetContainer(containerName), token);
                if (usage.DocumentCount is { } count)
                {
                    documents += count;
                }

                if (usage.TotalSizeKb is { } size)
                {
                    sizeKb += size;
                }
            }

            totalContainers += containerCount;
            totalDocuments += documents;
            totalSizeKb += sizeKb;
            rows.Add((databaseName, containerCount, documents, sizeKb));
            perDatabase.Add(new Dictionary<string, object?>
            {
                ["id"] = databaseName,
                ["containerCount"] = containerCount,
                ["documentCount"] = documents,
                ["totalSizeKb"] = sizeKb,
            });
        }

        mcpTable["totalContainers"] = totalContainers;
        mcpTable["documentCount"] = totalDocuments;
        mcpTable["totalSizeKb"] = totalSizeKb;
        mcpTable["databases"] = perDatabase;

        if (!renderOutput)
        {
            return;
        }

        var totalsTable = new Table();
        totalsTable.AddColumns(string.Empty, string.Empty);
        totalsTable.HideHeaders();
        totalsTable.AddRow(MessageService.GetString("command-stats-account-label-total-containers"), Theme.FormatTableValue(totalContainers.ToString(CultureInfo.InvariantCulture)));
        totalsTable.AddRow(MessageService.GetString("command-stats-account-label-total-documents"), Theme.FormatTableValue(FormatCount(totalDocuments)));
        totalsTable.AddRow(MessageService.GetString("command-stats-account-label-total-size"), Theme.FormatTableValue(FormatSize(totalSizeKb)));
        ShellInterpreter.Instance.Output.Render(ShellMessageKind.Result, totalsTable);

        if (rows.Count == 0)
        {
            return;
        }

        var databaseTable = new Table();
        databaseTable.AddColumn(MessageService.GetString("command-stats-account-databases-col-name"));
        databaseTable.AddColumn(MessageService.GetString("command-stats-account-databases-col-containers"));
        databaseTable.AddColumn(MessageService.GetString("command-stats-account-databases-col-count"));
        databaseTable.AddColumn(MessageService.GetString("command-stats-account-databases-col-size"));
        foreach (var row in rows.OrderByDescending(r => r.SizeKb))
        {
            databaseTable.AddRow(
                Theme.FormatTableValue(row.Name),
                Theme.FormatTableValue(row.ContainerCount.ToString(CultureInfo.InvariantCulture)),
                Theme.FormatTableValue(FormatCount(row.DocumentCount)),
                Theme.FormatTableValue(FormatSize(row.SizeKb)));
        }

        ShellInterpreter.Instance.Output.Render(ShellMessageKind.Result, databaseTable);
    }

    internal static void AddSessionUsage(ShellInterpreter shell, Dictionary<string, object?> mcpTable, bool renderOutput)
    {
        var sessionUsage = shell.SessionUsage;
        var currentRequestCharge = RequestChargeContext.CurrentRequestCharge;
        var requestCharge = sessionUsage.RequestCharge + currentRequestCharge;
        var chargedOperationCount = sessionUsage.ChargedOperationCount + (currentRequestCharge > 0 ? 1 : 0);
        var session = new Dictionary<string, object?>
        {
            ["requestCharge"] = requestCharge,
            ["chargedOperationCount"] = chargedOperationCount,
        };
        if (sessionUsage.RequestChargeWarningThreshold > 0)
        {
            session["requestChargeWarningThreshold"] = sessionUsage.RequestChargeWarningThreshold;
        }

        mcpTable["session"] = session;

        if (!renderOutput)
        {
            return;
        }

        ShellInterpreter.Instance.Output.MarkupLine(ShellMessageKind.Result, Theme.FormatSectionHeader(MessageService.GetString("command-stats-session-heading")));
        var table = new Table();
        table.AddColumns(string.Empty, string.Empty);
        table.HideHeaders();
        table.AddRow(
            MessageService.GetString("command-stats-session-request-charge"),
            Theme.FormatTableValue(requestCharge.ToString("0.##", CultureInfo.InvariantCulture)));
        table.AddRow(
            MessageService.GetString("command-stats-session-charged-operations"),
            Theme.FormatTableValue(chargedOperationCount.ToString(CultureInfo.InvariantCulture)));
        if (sessionUsage.RequestChargeWarningThreshold > 0)
        {
            table.AddRow(
            MessageService.GetString("command-stats-session-request-charge-warning-threshold"),
            Theme.FormatTableValue(sessionUsage.RequestChargeWarningThreshold.ToString("0.##", CultureInfo.InvariantCulture)));
        }

        ShellInterpreter.Instance.Output.Render(ShellMessageKind.Result, table);
    }

    private static async Task<ContainerUsageStats> ReadContainerUsageAsync(Container container, CancellationToken token)
    {
        var response = await container.ReadContainerAsync(new ContainerRequestOptions { PopulateQuotaInfo = true }, token);
        RequestChargeContext.Record(response.RequestCharge);
        return ParseResourceUsage(response.Headers[ResourceUsageHeader]);
    }

    private static async Task WriteDatabaseThroughputAsync(Database database, Dictionary<string, object?> mcpTable, bool renderOutput, CancellationToken token)
    {
        int? min = null;
        int? max = null;
        bool serverless = false;
        string? throughputError = null;
        try
        {
            var throughput = await database.ReadThroughputAsync(new RequestOptions(), token);
            RequestChargeContext.Record(throughput.RequestCharge);
            min = throughput.MinThroughput;
            max = throughput.Resource?.AutoscaleMaxThroughput ?? throughput.Resource?.Throughput ?? min;
        }
        catch (CosmosException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            RequestChargeContext.Record(ex.RequestCharge);

            // Database has no shared throughput; containers provide their own.
        }
        catch (CosmosException ex) when (ex.StatusCode == System.Net.HttpStatusCode.BadRequest && ThroughputErrors.IsServerlessThroughputError(ex.Message))
        {
            RequestChargeContext.Record(ex.RequestCharge);
            serverless = true;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // RBAC (401/403) or transient failures should not abort info after earlier sections printed.
            throughputError = ex.Message;
        }

        if (max is { } maxValue)
        {
            mcpTable["maxThroughput"] = maxValue;
        }

        if (min is { } minValue)
        {
            mcpTable["minThroughput"] = minValue;
        }

        if (!renderOutput)
        {
            return;
        }

        ShellInterpreter.Instance.Output.MarkupLine(ShellMessageKind.Result, Theme.FormatSectionHeader(MessageService.GetString("command-stats-throughput-heading")));

        if (throughputError is not null)
        {
            if (TryGetPrincipalIdFromRbacMessage(throughputError, out var rbacId, out var rbacRequest, out var rbacPermission))
            {
                AskForRBacPermissions(rbacId ?? string.Empty, rbacRequest ?? string.Empty, rbacPermission ?? string.Empty, indent: "\t");
            }
            else
            {
                ShellInterpreter.Instance.Output.Markup(ShellMessageKind.Result, "\t");
                ShellInterpreter.Instance.Output.MarkupLine(ShellMessageKind.Result, Theme.FormatError(throughputError));
            }
        }
        else if (serverless)
        {
            ShellInterpreter.Instance.Output.Markup(ShellMessageKind.Result, "\t");
            ShellInterpreter.Instance.Output.MarkupLine(ShellMessageKind.Result, Theme.FormatMuted(MessageService.GetString("command-settings-scale-serverless")));
        }
        else if (min.HasValue || max.HasValue)
        {
            var table = new Table();
            table.AddColumns(string.Empty, string.Empty);
            table.HideHeaders();
            if (max is { } renderedMaxValue)
            {
                table.AddRow(MessageService.GetString("command-stats-throughput-max"), Theme.FormatTableValue(renderedMaxValue.ToString(CultureInfo.InvariantCulture)));
            }

            if (min is { } renderedMinValue)
            {
                table.AddRow(MessageService.GetString("command-stats-throughput-min"), Theme.FormatTableValue(renderedMinValue.ToString(CultureInfo.InvariantCulture)));
            }

            ShellInterpreter.Instance.Output.Render(ShellMessageKind.Result, table);
        }
        else
        {
            ShellInterpreter.Instance.Output.Markup(ShellMessageKind.Result, "\t");
            ShellInterpreter.Instance.Output.MarkupLine(ShellMessageKind.Result, Theme.FormatMuted(MessageService.GetString("command-stats-database-shared-throughput-none")));
        }
    }

    private static async Task<List<Dictionary<string, object?>>> WritePartitionDistributionAsync(Container container, bool renderOutput, CancellationToken token)
    {
        if (renderOutput)
        {
            ShellInterpreter.Instance.Output.MarkupLine(ShellMessageKind.Result, Theme.FormatSectionHeader(MessageService.GetString("command-stats-partitions-heading")));
            ShellInterpreter.Instance.Output.Markup(ShellMessageKind.Result, "\t");
            ShellInterpreter.Instance.Output.MarkupLine(ShellMessageKind.Result, Theme.FormatMuted(MessageService.GetString("command-stats-partitions-cost-note")));
        }

        var ranges = await container.GetFeedRangesAsync(token);
        var counts = new List<long>(ranges.Count);
        foreach (var range in ranges)
        {
            counts.Add(await CountFeedRangeAsync(container, range, token));
        }

        long total = counts.Sum();
        var result = new List<Dictionary<string, object?>>(counts.Count);

        Table? table = null;
        if (renderOutput)
        {
            table = new Table();
            table.AddColumn(MessageService.GetString("command-stats-partitions-col-partition"));
            table.AddColumn(MessageService.GetString("command-stats-partitions-col-count"));
            table.AddColumn(MessageService.GetString("command-stats-partitions-col-share"));
        }

        for (int i = 0; i < counts.Count; i++)
        {
            double share = total > 0 ? (double)counts[i] / total * 100 : 0;
            if (table is not null)
            {
                table.AddRow(
                    Theme.FormatTableValue((i + 1).ToString(CultureInfo.InvariantCulture)),
                    Theme.FormatTableValue(FormatCount(counts[i])),
                    Theme.FormatTableValue(string.Create(CultureInfo.InvariantCulture, $"{share:0.#}%")));
            }

            result.Add(new Dictionary<string, object?>
            {
                ["partition"] = i + 1,
                ["documentCount"] = counts[i],
                ["sharePercent"] = Math.Round(share, 1),
            });
        }

        if (table is not null)
        {
            ShellInterpreter.Instance.Output.Render(ShellMessageKind.Result, table);
        }

        if (renderOutput && total > 0 && counts.Count > 1)
        {
            double largestShare = (double)counts.Max() / total * 100;
            ShellInterpreter.Instance.Output.Markup(ShellMessageKind.Result, "\t");
            ShellInterpreter.Instance.Output.MarkupLine(ShellMessageKind.Result, Theme.FormatMuted(MessageService.GetArgsString(
                "command-stats-partitions-skew",
                "percent",
                string.Create(CultureInfo.InvariantCulture, $"{largestShare:0.#}"))));
        }

        return result;
    }

    private static async Task<List<Dictionary<string, object?>>> WriteTopPartitionKeysAsync(Container container, IReadOnlyList<string> partitionKeyPaths, bool renderOutput, CancellationToken token)
    {
        if (renderOutput)
        {
            ShellInterpreter.Instance.Output.MarkupLine(ShellMessageKind.Result, Theme.FormatSectionHeader(MessageService.GetString("command-stats-detailed-heading")));
            ShellInterpreter.Instance.Output.Markup(ShellMessageKind.Result, "\t");
            ShellInterpreter.Instance.Output.MarkupLine(ShellMessageKind.Result, Theme.FormatMuted(MessageService.GetString("command-stats-detailed-cost-note")));
        }

        var result = new List<Dictionary<string, object?>>();
        if (partitionKeyPaths.Count == 0)
        {
            if (renderOutput)
            {
                ShellInterpreter.Instance.Output.Markup(ShellMessageKind.Result, "\t");
                ShellInterpreter.Instance.Output.MarkupLine(ShellMessageKind.Result, Theme.FormatMuted(MessageService.GetString("command-stats-na")));
            }

            return result;
        }

        var projections = new List<string>(partitionKeyPaths.Count);
        for (int i = 0; i < partitionKeyPaths.Count; i++)
        {
            projections.Add(string.Create(CultureInfo.InvariantCulture, $"{BuildPartitionKeyPathExpression(partitionKeyPaths[i])} AS pk{i}"));
        }

        var groupBy = partitionKeyPaths.Select(BuildPartitionKeyPathExpression);
        var queryText = $"SELECT {string.Join(", ", projections)}, COUNT(1) AS count FROM c GROUP BY {string.Join(", ", groupBy)}";

        var groups = new List<(string Key, long Count)>();
        using var iterator = container.GetItemQueryIterator<JsonElement>(new QueryDefinition(queryText));
        while (iterator.HasMoreResults)
        {
            var response = await iterator.ReadNextAsync(token);
            RequestChargeContext.Record(response.RequestCharge);
            foreach (var element in response)
            {
                long count = element.TryGetProperty("count", out var countProperty) && countProperty.TryGetInt64(out var parsed) ? parsed : 0;
                var keyParts = new List<string>(partitionKeyPaths.Count);
                for (int i = 0; i < partitionKeyPaths.Count; i++)
                {
                    keyParts.Add(element.TryGetProperty($"pk{i}", out var keyProperty) ? DescribeKeyValue(keyProperty) : MessageService.GetString("command-stats-na"));
                }

                groups.Add((string.Join(" / ", keyParts), count));
            }

            // Trim to the top N as results stream in so memory stays bounded for high-cardinality partition keys.
            if (groups.Count >= TopPartitionKeyLimit * 4)
            {
                groups = groups.OrderByDescending(g => g.Count).Take(TopPartitionKeyLimit).ToList();
            }
        }

        Table? table = null;
        if (renderOutput)
        {
            table = new Table();
            table.AddColumn(MessageService.GetString("command-stats-detailed-col-key"));
            table.AddColumn(MessageService.GetString("command-stats-detailed-col-count"));
        }

        foreach (var group in groups.OrderByDescending(g => g.Count).Take(TopPartitionKeyLimit))
        {
            if (table is not null)
            {
                table.AddRow(Theme.FormatTableValue(group.Key), Theme.FormatTableValue(FormatCount(group.Count)));
            }

            result.Add(new Dictionary<string, object?>
            {
                ["partitionKey"] = group.Key,
                ["documentCount"] = group.Count,
            });
        }

        if (table is not null)
        {
            ShellInterpreter.Instance.Output.Render(ShellMessageKind.Result, table);
        }

        return result;
    }

    private static async Task<long> CountFeedRangeAsync(Container container, FeedRange range, CancellationToken token)
    {
        long count = 0;
        using var iterator = container.GetItemQueryIterator<long>(
            range,
            new QueryDefinition("SELECT VALUE COUNT(1) FROM c"));
        while (iterator.HasMoreResults)
        {
            var response = await iterator.ReadNextAsync(token);
            RequestChargeContext.Record(response.RequestCharge);
            foreach (var value in response)
            {
                count += value;
            }
        }

        return count;
    }

    private static string DescribeKeyValue(JsonElement element)
    {
        return element.ValueKind switch
        {
            JsonValueKind.String => element.GetString() ?? string.Empty,
            JsonValueKind.Number => element.GetRawText(),
            JsonValueKind.True => "true",
            JsonValueKind.False => "false",
            JsonValueKind.Null => MessageService.GetString("command-stats-na"),
            JsonValueKind.Undefined => MessageService.GetString("command-stats-na"),
            _ => element.GetRawText(),
        };
    }

    private static string FormatCount(long? count)
    {
        return count?.ToString("N0", CultureInfo.InvariantCulture) ?? MessageService.GetString("command-stats-na");
    }

    /// <summary>
    /// Parses the Cosmos DB <c>x-ms-resource-usage</c> header into document count
    /// and storage sizes. The header is a semicolon-delimited list of key=value
    /// pairs, for example <c>documentsCount=42;documentsSize=128;collectionSize=160</c>.
    /// Sizes are expressed in kilobytes.
    /// </summary>
    internal static ContainerUsageStats ParseResourceUsage(string? header)
    {
        if (string.IsNullOrWhiteSpace(header))
        {
            return new ContainerUsageStats(null, null, null);
        }

        var values = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        foreach (var pair in header.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var separator = pair.IndexOf('=', StringComparison.Ordinal);
            if (separator <= 0)
            {
                continue;
            }

            var name = pair[..separator].Trim();
            var raw = pair[(separator + 1)..].Trim();
            if (long.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed))
            {
                values[name] = parsed;
            }
        }

        long? documentCount = values.TryGetValue("documentsCount", out var count) ? count : null;
        long? dataSizeKb = values.TryGetValue("documentsSize", out var dataSize) ? dataSize : null;
        long? totalSizeKb = values.TryGetValue("collectionSize", out var totalSize) ? totalSize : null;

        return new ContainerUsageStats(documentCount, dataSizeKb, totalSizeKb);
    }

    /// <summary>
    /// Builds a NoSQL property accessor expression for a partition key path so it
    /// can be projected and grouped in a query. <c>/category</c> becomes
    /// <c>c["category"]</c> and <c>/a/b</c> becomes <c>c["a"]["b"]</c>.
    /// </summary>
    internal static string BuildPartitionKeyPathExpression(string path)
    {
        var builder = new StringBuilder("c");
        var escapedSegments = path
            .Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(segment => segment
                .Replace("\\", "\\\\", StringComparison.Ordinal)
                .Replace("\"", "\\\"", StringComparison.Ordinal));
        foreach (var escaped in escapedSegments)
        {
            builder.Append('[').Append('"').Append(escaped).Append('"').Append(']');
        }

        return builder.ToString();
    }

    /// <summary>
    /// Formats a kilobyte value into a human readable size string (KB, MB, GB, TB).
    /// </summary>
    internal static string FormatSize(long? kilobytes)
    {
        if (kilobytes is null)
        {
            return MessageService.GetString("command-stats-na");
        }

        double value = kilobytes.Value;
        string[] units = ["KB", "MB", "GB", "TB", "PB"];
        int unit = 0;
        while (value >= 1024 && unit < units.Length - 1)
        {
            value /= 1024;
            unit++;
        }

        return string.Create(CultureInfo.InvariantCulture, $"{value:0.##} {units[unit]}");
    }

    private async Task<CommandState> ShowContainerSettingsAsync(ShellInterpreter shell, ConnectedState state, string databaseName, string containerName, CommandState commandState, bool renderOutput, CancellationToken token)
    {
        await ValidateContainerExistsAsync(state, databaseName, containerName, "info", token);
        var view = await CosmosResourceFacade.GetContainerSettingsAsync(state, databaseName, containerName, token);
        var mcpTable = new Dictionary<string, object?>();

        // Scale section - fail gracefully if it cannot be read
        if (renderOutput)
        {
            ShellInterpreter.Instance.Output.MarkupLine(ShellMessageKind.Result, Theme.FormatSectionHeader(MessageService.GetString("command-settings-scale-heading")));
        }

        switch (view.Throughput)
        {
            case ThroughputAvailability.Available:
                var minDisplay = view.MinThroughput?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? MessageService.GetString("command-settings-na");
                var maxDisplay = view.MaxThroughput?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? MessageService.GetString("command-settings-na");
                if (renderOutput)
                {
                    ShellInterpreter.Instance.Output.Markup(ShellMessageKind.Result, "\t");
                    ShellInterpreter.Instance.Output.MarkupLine(ShellMessageKind.Result, MessageService.GetArgsString("command-settings-scale-usage", "min", minDisplay, "max", maxDisplay));
                }

                if (view.MinThroughput.HasValue)
                {
                    mcpTable["minThroughput"] = view.MinThroughput.Value;
                }

                if (view.MaxThroughput.HasValue)
                {
                    mcpTable["maxThroughput"] = view.MaxThroughput.Value;
                }

                break;
            case ThroughputAvailability.NotConfigured:
                if (renderOutput)
                {
                    ShellInterpreter.Instance.Output.Markup(ShellMessageKind.Result, "\t");
                    ShellInterpreter.Instance.Output.MarkupLine(ShellMessageKind.Result, Theme.FormatMuted(MessageService.GetString("command-settings-na")));
                }

                break;
            case ThroughputAvailability.Serverless:
                if (renderOutput)
                {
                    ShellInterpreter.Instance.Output.Markup(ShellMessageKind.Result, "\t");
                    ShellInterpreter.Instance.Output.MarkupLine(ShellMessageKind.Result, Theme.FormatMuted(MessageService.GetString("command-settings-scale-serverless")));
                }

                break;
            default:
                if (renderOutput)
                {
                    if (TryGetPrincipalIdFromRbacMessage(view.ThroughputErrorMessage, out var rbacId, out var rbacRequest, out var rbacPermission))
                    {
                        AskForRBacPermissions(rbacId ?? string.Empty, rbacRequest ?? string.Empty, rbacPermission ?? string.Empty, indent: "\t");
                    }
                    else
                    {
                        ShellInterpreter.Instance.Output.Markup(ShellMessageKind.Result, "\t");
                        ShellInterpreter.Instance.Output.MarkupLine(ShellMessageKind.Result, Theme.FormatError(view.ThroughputErrorMessage ?? string.Empty));
                    }
                }

                break;
        }

        if (renderOutput)
        {
            ShellInterpreter.Instance.Output.MarkupLine(ShellMessageKind.Result, string.Empty);
        }

        mcpTable["id"] = view.ContainerName;
        mcpTable["partitionKey"] = view.PartitionKeyPaths;
        mcpTable["analyticalTTL"] = view.AnalyticalStorageTtl;
        mcpTable["uniqueKeyPolicy"] = view.UniqueKeyPolicy is { } uniqueKeyPolicy
            ? new { uniqueKeys = uniqueKeyPolicy.UniqueKeys.Select(key => new { paths = key.Paths }).ToArray() }
            : null;

        string ttl;
        if (view.AnalyticalStorageTtl == null ||
            view.AnalyticalStorageTtl == 0)
        {
            ttl = MessageService.GetString("command-settings-Off");
        }
        else if (view.AnalyticalStorageTtl == -1)
        {
            ttl = MessageService.GetString("command-settings-On");
        }
        else
        {
            ttl = MessageService.GetArgsString(
                  "command-settings-ttl-seconds",
                  "seconds",
                  view.AnalyticalStorageTtl);
        }

        Table? table = null;
        if (renderOutput)
        {
            ShellInterpreter.Instance.Output.MarkupLine(ShellMessageKind.Result, Theme.FormatSectionHeader(MessageService.GetString("command-settings-title")));
            table = new Table();
            table.AddColumns(string.Empty, string.Empty);
            table.AddRow(MessageService.GetString("command-settings-ttl-label"), Theme.FormatTableValue(ttl));
        }

        if (view.GeospatialType is { } geospatialType)
        {
            string geospatialLabel = string.Equals(geospatialType, "Geography", StringComparison.OrdinalIgnoreCase)
                ? MessageService.GetString("command-settings-geospatial-geography")
                : MessageService.GetString("command-settings-geospatial-geometry");
            if (table is not null)
            {
                table.AddRow(MessageService.GetString("command-settings-geospatial-label"), Theme.FormatTableValue(geospatialLabel));
            }

            mcpTable["geospatialType"] = geospatialType;
        }

        if (table is not null)
        {
            table.AddRow(MessageService.GetString("command-settings-partition-key-label"), Theme.FormatTableValue(string.Join(',', view.PartitionKeyPaths)));
            table.HideHeaders();
            ShellInterpreter.Instance.Output.Render(ShellMessageKind.Result, table);
        }

        // Full Text Policy section - show N/A when policy is unset
        if (renderOutput)
        {
            ShellInterpreter.Instance.Output.MarkupLine(ShellMessageKind.Result, Theme.FormatSectionHeader(MessageService.GetString("command-settings-fulltext-title")));
        }

        mcpTable["fullTextPolicy"] = null;
        if (view.FullTextPolicy is { } fullText)
        {
            Table? fullTextTable = null;
            if (renderOutput)
            {
                fullTextTable = new Table();
                fullTextTable.AddColumns(string.Empty, string.Empty);

                var defaultLanguage = string.IsNullOrEmpty(fullText.DefaultLanguage)
                    ? MessageService.GetString("command-settings-na")
                    : fullText.DefaultLanguage;
                fullTextTable.AddRow(
                    MessageService.GetString("command-settings-fulltext-default-language-label"),
                    Theme.FormatTableValue(defaultLanguage));
            }

            var mcpPaths = new List<Dictionary<string, object?>>();
            foreach (var path in fullText.Paths)
            {
                if (fullTextTable is not null)
                {
                    fullTextTable.AddRow(MessageService.GetString("command-settings-fulltext-path-label"), Theme.FormatTableValue(path.Path));
                    fullTextTable.AddRow(MessageService.GetString("command-settings-fulltext-language-label"), Theme.FormatTableValue(path.Language ?? string.Empty));
                }

                mcpPaths.Add(new Dictionary<string, object?>
                {
                    { "path", path.Path },
                    { "language", path.Language },
                });
            }

            mcpTable["fullTextPolicy"] = new Dictionary<string, object?>
            {
                { "defaultLanguage", fullText.DefaultLanguage },
                { "fullTextPaths", mcpPaths },
            };
            if (fullTextTable is not null)
            {
                fullTextTable.HideHeaders();
                ShellInterpreter.Instance.Output.Render(ShellMessageKind.Result, fullTextTable);
            }
        }
        else if (renderOutput)
        {
            ShellInterpreter.Instance.Output.Markup(ShellMessageKind.Result, "\t");
            ShellInterpreter.Instance.Output.MarkupLine(ShellMessageKind.Result, Theme.FormatMuted(MessageService.GetString("command-settings-na")));
        }

        // Indexing Policy section - compact summary; use 'index show' for the full policy
        if (renderOutput)
        {
            ShellInterpreter.Instance.Output.MarkupLine(ShellMessageKind.Result, Theme.FormatSectionHeader(MessageService.GetString("command-settings-indexing-title")));
        }

        if (view.IndexingPolicy is { } indexing)
        {
            if (renderOutput)
            {
                var indexingTable = new Table();
                indexingTable.AddColumns(string.Empty, string.Empty);

                indexingTable.AddRow(
                    MessageService.GetString("command-settings-indexing-mode-label"),
                    Theme.FormatTableValue(indexing.IndexingMode));
                indexingTable.AddRow(
                    MessageService.GetString("command-settings-indexing-automatic-label"),
                    Theme.FormatTableValue(indexing.Automatic.ToString(CultureInfo.InvariantCulture)));
                indexingTable.AddRow(
                    MessageService.GetString("command-settings-indexing-paths-label"),
                    Theme.FormatTableValue(MessageService.GetArgsString(
                        "command-settings-indexing-paths-value",
                        "included",
                        indexing.IncludedPathCount,
                        "excluded",
                        indexing.ExcludedPathCount)));

                if (indexing.CompositeIndexCount > 0)
                {
                    indexingTable.AddRow(
                        MessageService.GetString("command-settings-indexing-composite-label"),
                        Theme.FormatTableValue(indexing.CompositeIndexCount.ToString(CultureInfo.InvariantCulture)));
                }

                if (indexing.SpatialIndexCount > 0)
                {
                    indexingTable.AddRow(
                        MessageService.GetString("command-settings-indexing-spatial-label"),
                        Theme.FormatTableValue(indexing.SpatialIndexCount.ToString(CultureInfo.InvariantCulture)));
                }

                if (indexing.VectorIndexCount > 0)
                {
                    indexingTable.AddRow(
                        MessageService.GetString("command-settings-indexing-vector-label"),
                        Theme.FormatTableValue(indexing.VectorIndexCount.ToString(CultureInfo.InvariantCulture)));
                }

                indexingTable.HideHeaders();
                ShellInterpreter.Instance.Output.Render(ShellMessageKind.Result, indexingTable);
            }

            mcpTable["indexingPolicy"] = new Dictionary<string, object?>
            {
                { "indexingMode", indexing.IndexingMode },
                { "automatic", indexing.Automatic },
                { "includedPaths", indexing.IncludedPathCount },
                { "excludedPaths", indexing.ExcludedPathCount },
                { "compositeIndexes", indexing.CompositeIndexCount },
                { "spatialIndexes", indexing.SpatialIndexCount },
                { "vectorIndexes", indexing.VectorIndexCount },
            };
        }
        else if (renderOutput)
        {
            ShellInterpreter.Instance.Output.Markup(ShellMessageKind.Result, "\t");
            ShellInterpreter.Instance.Output.MarkupLine(ShellMessageKind.Result, Theme.FormatMuted(MessageService.GetString("command-settings-na")));
        }

        // Usage section - document count and storage size
        var container = state.Client.GetDatabase(databaseName).GetContainer(containerName);
        var usage = await ReadContainerUsageAsync(container, token);
        mcpTable["documentCount"] = usage.DocumentCount;
        mcpTable["dataSizeKb"] = usage.DataSizeKb;
        if (this.Detailed)
        {
            mcpTable["indexSizeKb"] = usage.IndexSizeKb;
        }

        mcpTable["totalSizeKb"] = usage.TotalSizeKb;

        if (renderOutput)
        {
            ShellInterpreter.Instance.Output.MarkupLine(ShellMessageKind.Result, Theme.FormatSectionHeader(MessageService.GetString("command-settings-usage-heading")));

            var usageTable = new Table();
            usageTable.AddColumns(string.Empty, string.Empty);
            usageTable.HideHeaders();
            usageTable.AddRow(MessageService.GetString("command-stats-label-document-count"), Theme.FormatTableValue(FormatCount(usage.DocumentCount)));
            usageTable.AddRow(MessageService.GetString("command-stats-label-data-size"), Theme.FormatTableValue(FormatSize(usage.DataSizeKb)));
            if (this.Detailed)
            {
                usageTable.AddRow(MessageService.GetString("command-stats-label-index-size"), Theme.FormatTableValue(FormatSize(usage.IndexSizeKb)));
            }

            usageTable.AddRow(MessageService.GetString("command-stats-label-total-size"), Theme.FormatTableValue(FormatSize(usage.TotalSizeKb)));
            ShellInterpreter.Instance.Output.Render(ShellMessageKind.Result, usageTable);
        }

        if (this.Partitions)
        {
            mcpTable["partitions"] = await WritePartitionDistributionAsync(container, renderOutput, token);
        }

        if (this.Detailed)
        {
            mcpTable["topPartitionKeys"] = await WriteTopPartitionKeysAsync(container, view.PartitionKeyPaths, renderOutput, token);
        }

        AddSessionUsage(shell, mcpTable, renderOutput);
        commandState.Result = new ShellJson(JsonSerializer.SerializeToElement(mcpTable));
        commandState.RenderUser = renderOutput ? () => { } : null;
        return commandState;
    }

    private async Task<CommandState> ShowDatabaseSettingsAsync(ShellInterpreter shell, ConnectedState state, string databaseName, CommandState commandState, bool renderOutput, CancellationToken token)
    {
        await ValidateDatabaseExistsAsync(state, databaseName, "info", token);

        var database = state.Client.GetDatabase(databaseName);

        long totalDocuments = 0;
        long totalSizeKb = 0;
        var perContainer = new List<Dictionary<string, object?>>();
        var rows = new List<(string Name, long? Count, long? SizeKb)>();

        await foreach (var name in EnumerateContainerNamesAsync(state, databaseName, "info", token))
        {
            var usage = await ReadContainerUsageAsync(database.GetContainer(name), token);
            if (usage.DocumentCount is { } count)
            {
                totalDocuments += count;
            }

            if (usage.TotalSizeKb is { } size)
            {
                totalSizeKb += size;
            }

            rows.Add((name, usage.DocumentCount, usage.TotalSizeKb));
            if (this.Detailed)
            {
                perContainer.Add(new Dictionary<string, object?>
                {
                    ["id"] = name,
                    ["documentCount"] = usage.DocumentCount,
                    ["totalSizeKb"] = usage.TotalSizeKb,
                });
            }
        }

        var mcpTable = new Dictionary<string, object?>
        {
            ["id"] = databaseName,
            ["containerCount"] = rows.Count,
            ["documentCount"] = totalDocuments,
            ["totalSizeKb"] = totalSizeKb,
        };

        if (renderOutput)
        {
            ShellInterpreter.Instance.Output.MarkupLine(ShellMessageKind.Result, Theme.FormatSectionHeader(MessageService.GetString("command-stats-database-heading")));

            var table = new Table();
            table.AddColumns(string.Empty, string.Empty);
            table.HideHeaders();
            table.AddRow(MessageService.GetString("command-stats-database-label-id"), Theme.FormatTableValue(databaseName));
            table.AddRow(MessageService.GetString("command-stats-database-label-container-count"), Theme.FormatTableValue(rows.Count.ToString(CultureInfo.InvariantCulture)));
            table.AddRow(MessageService.GetString("command-stats-database-label-total-documents"), Theme.FormatTableValue(FormatCount(totalDocuments)));
            table.AddRow(MessageService.GetString("command-stats-database-label-total-size"), Theme.FormatTableValue(FormatSize(totalSizeKb)));
            ShellInterpreter.Instance.Output.Render(ShellMessageKind.Result, table);
        }

        await WriteDatabaseThroughputAsync(database, mcpTable, renderOutput, token);

        if (renderOutput && this.Detailed && rows.Count > 0)
        {
            ShellInterpreter.Instance.Output.MarkupLine(ShellMessageKind.Result, Theme.FormatSectionHeader(MessageService.GetString("command-stats-containers-heading")));
            var containerTable = new Table();
            containerTable.AddColumn(MessageService.GetString("command-stats-containers-col-name"));
            containerTable.AddColumn(MessageService.GetString("command-stats-containers-col-count"));
            containerTable.AddColumn(MessageService.GetString("command-stats-containers-col-size"));
            foreach (var row in rows.OrderByDescending(r => r.SizeKb ?? 0))
            {
                containerTable.AddRow(
                    Theme.FormatTableValue(row.Name),
                    Theme.FormatTableValue(FormatCount(row.Count)),
                    Theme.FormatTableValue(FormatSize(row.SizeKb)));
            }

            ShellInterpreter.Instance.Output.Render(ShellMessageKind.Result, containerTable);
        }

        if (this.Detailed)
        {
            mcpTable["containers"] = perContainer;
        }

        AddSessionUsage(shell, mcpTable, renderOutput);
        commandState.Result = new ShellJson(JsonSerializer.SerializeToElement(mcpTable));
        commandState.RenderUser = renderOutput ? () => { } : null;
        return commandState;
    }

    private async Task<CommandState> PrintOverviewAsync(ShellInterpreter shell, ConnectedState state, CommandState commandState, bool renderOutput, CancellationToken token)
    {
        var client = state.Client;
        var acc = await client.ReadAccountAsync();

        var databaseNames = new List<string>();
        await foreach (var name in EnumerateDatabaseNamesAsync(state, "info", token))
        {
            databaseNames.Add(name);
        }

        if (renderOutput)
        {
            ShellInterpreter.Instance.Output.MarkupLine(ShellMessageKind.Result, Theme.FormatSectionHeader(MessageService.GetString("command-settings-overview")));

            var table = new Table();
            table.AddColumns(string.Empty, string.Empty, string.Empty, string.Empty);
            table.AddRow(MessageService.GetString("command-settings-account_id"), Theme.FormatTableValue(acc.Id), MessageService.GetString("command-settings-read_locations"), Theme.FormatTableValue(string.Join(", ", acc.ReadableRegions.Select(location => location.Name))));
            table.AddRow(MessageService.GetString("command-settings-uri"), Theme.FormatTableValue(client.Endpoint.ToString()), MessageService.GetString("command-settings-write_locations"), Theme.FormatTableValue(string.Join(", ", acc.WritableRegions.Select(location => location.Name))));
            table.AddRow(MessageService.GetString("command-stats-account-label-database-count"), Theme.FormatTableValue(databaseNames.Count.ToString(CultureInfo.InvariantCulture)), string.Empty, string.Empty);
            table.HideHeaders();
            ShellInterpreter.Instance.Output.Render(ShellMessageKind.Result, table);
        }

        var mcpTable = new Dictionary<string, object?>
        {
            ["accountId"] = acc.Id,
            ["uri"] = client.Endpoint.ToString(),
            ["readLocations"] = acc.ReadableRegions.Select(location => location.Name).ToArray(),
            ["writeLocations"] = acc.WritableRegions.Select(location => location.Name).ToArray(),
            ["databaseCount"] = databaseNames.Count,
        };

        if (this.Detailed)
        {
            await WriteAccountDatabaseBreakdownAsync(state, databaseNames, mcpTable, renderOutput, token);
        }

        AddSessionUsage(shell, mcpTable, renderOutput);
        commandState.Result = new ShellJson(JsonSerializer.SerializeToElement(mcpTable));
        commandState.RenderUser = renderOutput ? () => { } : null;
        return commandState;
    }

    internal sealed record ContainerUsageStats(long? DocumentCount, long? DataSizeKb, long? TotalSizeKb)
    {
        public long? IndexSizeKb => this.TotalSizeKb is { } total && this.DataSizeKb is { } data
            ? Math.Max(0, total - data)
            : null;
    }
}
