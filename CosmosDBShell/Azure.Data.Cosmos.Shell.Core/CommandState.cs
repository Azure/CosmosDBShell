// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation.  All rights reserved.
// ------------------------------------------------------------

namespace Azure.Data.Cosmos.Shell.Core;

using System.Linq;
using System.Text;
using System.Text.Json;
using Azure.Data.Cosmos.Shell.Parser;
using Azure.Data.Cosmos.Shell.Util;

/// <summary>
/// Represents the state of a command in the Cosmos Shell, including output formatting and result handling.
/// </summary>
public partial class CommandState
{
    private OutputFormat outputFormat;
    private ShellObject? result;
    private List<CommandWarning> warnings = [];
    private HashSet<CommandWarning> warningSet = [];
    private Queue<CommandWarning> pendingWarnings = [];
    private HashSet<CommandWarning> pendingWarningSet = [];
    private Queue<CommandWarning> updatedWarnings = [];
    private HashSet<CommandWarning> updatedWarningSet = [];
    private Queue<CommandWarning> deferredWarnings = [];
    private HashSet<CommandWarning> deferredWarningSet = [];

    /// <summary>
    /// Gets a value indicating whether this <see cref="CommandState"/> represents an error state.
    /// </summary>
    public virtual bool IsError => false;

    /// <summary>
    /// Gets the exit code for the command state. Default is 0.
    /// </summary>
    public virtual int ExitCode => 0;

    /// <summary>
    /// Gets or sets the output format for the command result. Assigning a value marks the
    /// format as explicitly chosen so <see cref="ShellInterpreter.PrintState"/> does not
    /// overwrite it with the session default.
    /// </summary>
    public OutputFormat OutputFormat
    {
        get
        {
            return this.outputFormat;
        }

        set
        {
            this.outputFormat = value;
            this.OutputFormatExplicitlySet = true;
        }
    }

    /// <summary>
    /// Gets a value indicating whether <see cref="OutputFormat"/> was explicitly set by a
    /// command (via a per-command <c>--format</c> option or direct assignment). When false,
    /// <see cref="ShellInterpreter.PrintState"/> applies the session default format.
    /// </summary>
    internal bool OutputFormatExplicitlySet { get; private set; }

    internal ShellObject? Result
    {
        get
        {
            return this.result;
        }

        set
        {
            this.result = value;
            this.ResultVersion++;
        }
    }

    internal long ResultVersion { get; private set; }

    // Bind approval to the exact command, even if an execution path reuses this state.
    internal CosmosCommand? McpApprovedCommand { get; set; }

    // Set only by a pipe stage and consumed by the receiving command.
    internal bool HasPipelineInput { get; set; }

    internal bool HasExpressionPipelineInput { get; set; }

    internal List<CommandWarning> Warnings => this.warnings;

    internal bool OutputRendered { get; set; }

    internal bool UserCancellationHandled { get; set; }

    /// <summary>
    /// Gets or sets an optional delegate that renders the result for a human on an
    /// interactive terminal. When set and the effective format is <see cref="OutputFormat.User"/>,
    /// <see cref="ShellInterpreter.PrintState"/> invokes it instead of printing raw JSON.
    /// It is never invoked for redirected, piped, or machine-mode output.
    /// </summary>
    internal Action? RenderUser { get; set; }

    /// <summary>
    /// Gets or sets an optional delegate that supplies a <see cref="TabularData"/> for the
    /// CSV and Table output formats. When set, <see cref="GenerateOutputText"/> renders that
    /// table (as CSV or a bordered grid depending on <see cref="OutputFormat"/>) instead of
    /// deriving columns from the JSON result. This lets a command control headers and row
    /// shape while sharing one source for both machine formats.
    /// </summary>
    internal Func<TabularData>? RenderTabular { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether this result is a resumable page.
    /// </summary>
    internal bool IsPage { get; set; }

    /// <summary>
    /// Gets or sets the token for retrieving the next page. A <see langword="null"/> token
    /// indicates exhaustion only when <see cref="IncompleteWithoutContinuation"/> is false;
    /// otherwise the result is truncated and cannot be resumed.
    /// </summary>
    internal string? ContinuationToken { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the result stops short of the full result set and
    /// cannot be resumed. Some Cosmos query pipelines complete successfully but never export a
    /// continuation token, so a missing token alone must not be read as an exhausted result set.
    /// </summary>
    internal bool IncompleteWithoutContinuation { get; set; }

    /// <summary>
    /// Gets or sets the Cosmos DB request charge (in RUs) consumed by the command, when applicable.
    /// Data-plane commands set this so consumers such as the MCP structured payload can report cost uniformly.
    /// </summary>
    internal double? RequestCharge { get; set; }

    internal bool BreakBlock { get; set; } = false;

    internal bool ContinueBlock { get; set; } = false;

    internal bool ReturnFunc { get; set; } = false;

    internal ShellObject? ReturnValue { get; set; } = null;

    internal CommandWarning AddWarning(string message)
    {
        var warning = new CommandWarning(message);
        this.warnings.Add(warning);
        this.warningSet.Add(warning);
        this.pendingWarnings.Enqueue(warning);
        this.pendingWarningSet.Add(warning);
        return warning;
    }

    internal void UpdateWarning(CommandWarning warning, string message)
    {
        if (string.Equals(warning.Message, message, StringComparison.Ordinal))
        {
            return;
        }

        warning.UpdateMessage(message);
        if (warning.IsRendered && this.updatedWarningSet.Add(warning))
        {
            this.updatedWarnings.Enqueue(warning);
        }
    }

    internal List<CommandWarning> TakePendingWarnings() => this.TakeWarnings(this.pendingWarnings, this.pendingWarningSet);

    internal List<CommandWarning> TakeUpdatedWarnings() => this.TakeWarnings(this.updatedWarnings, this.updatedWarningSet);

    internal List<CommandWarning> TakeDeferredWarnings() => this.TakeWarnings(this.deferredWarnings, this.deferredWarningSet);

    internal void DeferWarning(CommandWarning warning)
    {
        if (this.deferredWarningSet.Add(warning))
        {
            this.deferredWarnings.Enqueue(warning);
        }
    }

    internal void ShareWarningsFrom(CommandState source)
    {
        if (!ReferenceEquals(this.warnings, source.warnings))
        {
            foreach (var warning in this.warnings.Where(warning => source.warningSet.Add(warning)))
            {
                source.warnings.Add(warning);
            }

            foreach (var warning in this.pendingWarnings.Where(warning => source.pendingWarningSet.Add(warning)))
            {
                source.pendingWarnings.Enqueue(warning);
            }

            foreach (var warning in this.updatedWarnings.Where(warning => source.updatedWarningSet.Add(warning)))
            {
                source.updatedWarnings.Enqueue(warning);
            }

            foreach (var warning in this.deferredWarnings.Where(warning => source.deferredWarningSet.Add(warning)))
            {
                source.deferredWarnings.Enqueue(warning);
            }
        }

        this.warnings = source.warnings;
        this.warningSet = source.warningSet;
        this.pendingWarnings = source.pendingWarnings;
        this.pendingWarningSet = source.pendingWarningSet;
        this.updatedWarnings = source.updatedWarnings;
        this.updatedWarningSet = source.updatedWarningSet;
        this.deferredWarnings = source.deferredWarnings;
        this.deferredWarningSet = source.deferredWarningSet;
    }

    private List<CommandWarning> TakeWarnings(Queue<CommandWarning> queue, HashSet<CommandWarning> set)
    {
        var result = new List<CommandWarning>(queue.Count);
        while (queue.TryDequeue(out var warning))
        {
            set.Remove(warning);
            result.Add(warning);
        }

        return result;
    }

    internal void ResetOutputFormat()
    {
        this.outputFormat = default;
        this.OutputFormatExplicitlySet = false;
    }

    internal void SetFormat(string? outputFormat)
    {
        if (outputFormat == null)
        {
            return;
        }

        if (OutputFormats.TryParse(outputFormat, out var parsed))
        {
            this.OutputFormat = parsed;
            return;
        }

        throw new ArgumentException(MessageService.GetString("error-invalid_output_format", new Dictionary<string, object> { { "format", outputFormat } }));
    }

    internal string GenerateOutputText()
    {
        if (this.Result == null)
        {
            return string.Empty;
        }

        var evaluatedResult = this.Result.ConvertShellObject(DataType.Json);
        if (evaluatedResult == null)
        {
            throw new InvalidOperationException("Output result evaluation returned null");
        }

        var json = (JsonElement)evaluatedResult;
        switch (this.OutputFormat)
        {
            case OutputFormat.User:
            case OutputFormat.JSon:
                {
                    var options = new JsonWriterOptions
                    {
                        Indented = true,
                    };
                    using var stream = new MemoryStream();
                    using var writer = new Utf8JsonWriter(stream, options);

                    json.WriteTo(writer);

                    writer.Flush();
                    return Encoding.UTF8.GetString(stream.ToArray());
                }

            case OutputFormat.CSV:
                if (this.RenderTabular is { } csvProvider)
                {
                    return FromTabular(csvProvider()).ToString();
                }

                if (json.ValueKind == JsonValueKind.Object)
                {
                    if (TryGetListProperty(json, out var csvList))
                    {
                        return ResultToTable([.. csvList.EnumerateArray()]).ToString();
                    }

                    return ResultToTable([json]).ToString();
                }

                var table = ResultToTable(json.EnumerateArray().ToArray());
                return table.ToString();
            case OutputFormat.Table:
                if (this.RenderTabular is { } tableProvider)
                {
                    return FromTabular(tableProvider()).ToGridString();
                }

                if (json.ValueKind == JsonValueKind.Object)
                {
                    if (TryGetListProperty(json, out var tableList))
                    {
                        return ResultToTable([.. tableList.EnumerateArray()]).ToGridString();
                    }

                    return ResultToTable([json]).ToGridString();
                }

                return ResultToTable(json.EnumerateArray().ToArray()).ToGridString();
            default:
                throw new InvalidOperationException("OutputFormat invalid " + this.OutputFormat);
        }
    }

    internal sealed class HandledCancellationException(CommandState state, CancellationToken token) : OperationCanceledException(token)
    {
        internal CommandState State { get; } = state;
    }

    internal sealed class FailureException : Exception
    {
        public FailureException(CommandState state)
            : base(
                state is ParserErrorCommandState parserError ? string.Join("; ", parserError.Errors.Select(error => error.Message)) : (state as ErrorCommandState)?.Exception.Message ?? MessageService.GetString("script-error-expression-failed"),
                (state as ErrorCommandState)?.Exception)
        {
            this.State = state;
        }

        public CommandState State { get; }
    }
}
