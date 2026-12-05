// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation.  All rights reserved.
// ------------------------------------------------------------

using System.CommandLine;
using System.CommandLine.Parsing;
using System.Globalization;
using System.Reflection;
using Azure.Data.Cosmos.Shell.Commands;
using Azure.Data.Cosmos.Shell.Core;
#if !COSMOSDBSHELL_NO_MCP_LSP
using Azure.Data.Cosmos.Shell.Lsp;
using Azure.Data.Cosmos.Shell.Mcp;
#endif
using Azure.Data.Cosmos.Shell.Util;
using Microsoft.Azure.Cosmos;
#if !COSMOSDBSHELL_NO_MCP_LSP
using Microsoft.Extensions.Hosting;
#endif
using Spectre.Console;

internal class Program
{
    private const int DefaultMcpPort = 6128;

    internal static async Task<(CommandState State, bool Interrupted)> ExecuteStartupCommandAsync(ShellInterpreter shell, string command)
    {
        using var cancellation = ShellInterpreter.UserCancellationTokenSource;
        var state = await shell.ExecuteCommandAsync(command, cancellation.Token, cancellationIsError: true);
        return (state, cancellation.IsCancellationRequested);
    }

    internal static async Task<(CommandState? State, bool Interrupted)> ExecuteStartupInputAsync(ShellInterpreter shell, TextReader input)
    {
        using var cancellation = ShellInterpreter.UserCancellationTokenSource;
        var token = cancellation.Token;
        try
        {
            // Console.In can perform synchronous reads even through its async API.
            var script = await Task.Run(() => input.ReadToEndAsync(token), token).WaitAsync(token);
            token.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(script))
            {
                return (null, false);
            }

            var state = await shell.ExecuteCommandAsync(script + Environment.NewLine, token, cancellationIsError: true);
            return (state, cancellation.IsCancellationRequested);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            return (new ErrorCommandState(new OperationCanceledException(token)), true);
        }
    }

    public static async Task Main(string[] args)
    {
        // Normalize argv first so that any --lsp/--stdio token that is part
        // of a -c/-k command tail is absorbed as command text and does not
        // accidentally trigger LSP mode.
        args = NormalizeArguments(args);

#if !COSMOSDBSHELL_NO_MCP_LSP
        // Handle LSP mode early, before any other code can write to stdout.
        // The LSP protocol requires exclusive access to stdin/stdout. Only
        // inspect the prefix before -c / -k so that a command tail of literally
        // "--lsp" or "--stdio" is forwarded to the shell command rather than
        // accidentally starting the LSP server.
        var preCommandLsp = TakePreCommandArgs(args);
        if (preCommandLsp.Any(a => a is "--lsp" or "--stdio"))
        {
            var server = await LspServer.CreateLanguageServerAsync();
            await server.WaitForExit;
            return;
        }
#endif

        IDisposable? host = null;
        TracingBootstrap? tracing = null;
        try
        {
            if (Environment.GetEnvironmentVariable("COSMOSDB_SHELL_UI_LANGUAGE") is { Length: > 0 } language)
            {
                // MessageService uses the English catalog for the invariant UI culture.
                var culture = language.Equals("en", StringComparison.OrdinalIgnoreCase)
                    ? CultureInfo.InvariantCulture
                    : CultureInfo.GetCultureInfo(language);
                CultureInfo.DefaultThreadCurrentUICulture = culture;
                CultureInfo.CurrentUICulture = culture;
            }

            // --help / --version handled manually so we can render our own
            // localized usage and version heading. Only inspect the prefix
            // before -c / -k so that a command tail of literally "--help" or
            // "--version" (e.g. `-c --help`) is forwarded to the shell command
            // instead of intercepted here.
            var preCommandArgs = TakePreCommandArgs(args);
            if (preCommandArgs.Any(a => a is "--help" or "-h" or "-?" or "/?" or "/h"))
            {
                ShellInterpreter.Instance.Output.WriteResult(BuildHelpText());
                return;
            }

            if (preCommandArgs.Any(a => a is "--version"))
            {
                WriteVersionHeading();
                return;
            }

            var (rootCommand, optionMap) = BuildRootCommand();
            var parseResult = rootCommand.Parse(args);

            if (parseResult.Errors.Count > 0)
            {
                var outputMode = parseResult.GetValue(optionMap.Output);
                var quiet = parseResult.GetValue(optionMap.Quiet);
                var isNonInteractive = !string.IsNullOrWhiteSpace(
                    parseResult.GetValue(optionMap.ExecuteAndQuit));

                var isMachineMode = OutputPolicy.IsMachineMode(outputMode, quiet, isNonInteractive);
                if (isMachineMode)
                {
                    var errorStrings = GetParseErrorMessages(parseResult);
                    var errObj = new
                    {
                        status = "error",
                        error = string.Join("; ", errorStrings),
                    };
                    WriteErrorLine(System.Text.Json.JsonSerializer.Serialize(errObj));
                }
                else
                {
                    foreach (var error in GetParseErrorMessages(parseResult))
                    {
                        ShellOutput.StandardError.WriteLine(ShellMessageKind.Error, error);
                    }

                    ShellInterpreter.Instance.Output.WriteLine(ShellMessageKind.Result, BuildHelpText());
                }

                Environment.ExitCode = ShellExitCode.UsageError;
                return;
            }

            var o = new CosmosShellOptions
            {
                Output = parseResult.GetValue(optionMap.Output),
                Quiet = parseResult.GetValue(optionMap.Quiet),
                ColorSystem = parseResult.GetValue(optionMap.ColorSystem),
                ExecuteAndQuit = parseResult.GetValue(optionMap.ExecuteAndQuit),
                ExecuteAndContinue = parseResult.GetValue(optionMap.ExecuteAndContinue),
                ClearHistory = parseResult.GetValue(optionMap.ClearHistory),
                ConnectionString = parseResult.GetValue(optionMap.ConnectionString),
                ConnectionMode = parseResult.GetValue(optionMap.ConnectionMode),
                ConnectTenant = parseResult.GetValue(optionMap.ConnectTenant),
                ConnectHint = parseResult.GetValue(optionMap.ConnectHint),
                ConnectAuthorityHost = parseResult.GetValue(optionMap.ConnectAuthorityHost),
                ConnectManagedIdentity = parseResult.GetValue(optionMap.ConnectManagedIdentity),
                ConnectSubscription = parseResult.GetValue(optionMap.ConnectSubscription),
                ConnectResourceGroup = parseResult.GetValue(optionMap.ConnectResourceGroup),
                ConnectVSCodeCredential = parseResult.GetValue(optionMap.ConnectVSCodeCredential),
                ConnectAzureCli = parseResult.GetValue(optionMap.ConnectAzureCli),
                Database = parseResult.GetValue(optionMap.Database),
                Container = parseResult.GetValue(optionMap.Container),
                StartLspServer = parseResult.GetValue(optionMap.StartLspServer),
                LspStdio = parseResult.GetValue(optionMap.LspStdio),
                Verbose = parseResult.GetValue(optionMap.Verbose),
                Theme = parseResult.GetValue(optionMap.Theme),
            };

            // --mcp supports an optional value: when the option is present without
            // an integer, fall back to the default port.
            var mcpResult = parseResult.GetResult(optionMap.McpPort);
            if (mcpResult is not null)
            {
                var mcpValue = parseResult.GetValue(optionMap.McpPort);
                o.McpPort = mcpValue ?? DefaultMcpPort;
            }

            // --diagnostics supports an optional value: when present without a path,
            // logging is written to a timestamped file in the config directory.
            var diagnosticsResult = parseResult.GetResult(optionMap.Diagnostics);
            if (diagnosticsResult is not null)
            {
                o.EnableDiagnostics = true;
                var diagnosticsValue = parseResult.GetValue(optionMap.Diagnostics);
                o.DiagnosticsPath = string.IsNullOrWhiteSpace(diagnosticsValue) ? null : diagnosticsValue;
            }

            // --otel supports an optional value: when present without an endpoint,
            // tracing is still enabled (emitting a sampled traceparent) and the
            // OTLP endpoint, if any, falls back to the standard environment variable.
            var otelResult = parseResult.GetResult(optionMap.Otel);
            if (otelResult is not null)
            {
                o.EnableTracing = true;
                var otelValue = parseResult.GetValue(optionMap.Otel);
                o.OtlpEndpoint = string.IsNullOrWhiteSpace(otelValue)
                    ? Environment.GetEnvironmentVariable("OTEL_EXPORTER_OTLP_ENDPOINT")
                    : otelValue;

                // Validate the endpoint up front so a malformed --otel value (or
                // OTEL_EXPORTER_OTLP_ENDPOINT) yields a clean error instead of an
                // unhandled exception when the exporter is created.
                if (!string.IsNullOrWhiteSpace(o.OtlpEndpoint)
                    && !Uri.TryCreate(o.OtlpEndpoint, UriKind.Absolute, out _))
                {
                    Environment.ExitCode = ShellExitCode.UsageError;
                    var msg = MessageService.GetArgsString(
                        "otel-error-invalid-endpoint", "endpoint", o.OtlpEndpoint);
                    var inMachineMode = OutputPolicy.IsMachineMode(
                        o.Output, o.Quiet, !string.IsNullOrWhiteSpace(o.ExecuteAndQuit));

                    if (inMachineMode)
                    {
                        WriteErrorLine(System.Text.Json.JsonSerializer.Serialize(new { status = "error", error = msg }));
                    }
                    else
                    {
                        ShellOutput.StandardError.WriteLine(ShellMessageKind.Error, msg);
                    }

                    return;
                }
            }

            if (!string.IsNullOrWhiteSpace(o.ExecuteAndQuit) && !string.IsNullOrWhiteSpace(o.ExecuteAndContinue))
            {
                Environment.ExitCode = ShellExitCode.UsageError;
                var inMachineMode = OutputPolicy.IsMachineMode(
                    o.Output, o.Quiet, !string.IsNullOrWhiteSpace(o.ExecuteAndQuit));

                if (inMachineMode)
                {
                    var errObj = new
                    {
                        status = "error",
                        error = MessageService.GetString("error-mutually-exclusive-options"),
                    };
                    WriteErrorLine(System.Text.Json.JsonSerializer.Serialize(errObj));
                }
                else
                {
                    ShellOutput.StandardError.WriteLine(ShellMessageKind.Error, MessageService.GetString("error-mutually-exclusive-options"));
                }

                return;
            }

            var executeAndQuitCommand = string.IsNullOrWhiteSpace(o.ExecuteAndQuit) ? null : o.ExecuteAndQuit;
            var executeAndContinueCommand = string.IsNullOrWhiteSpace(o.ExecuteAndContinue) ? null : o.ExecuteAndContinue;
            var explicitCommand = executeAndContinueCommand ?? executeAndQuitCommand;

            if (string.IsNullOrWhiteSpace(o.Output) && !string.IsNullOrWhiteSpace(executeAndQuitCommand))
            {
                o.Output = "json";
            }

            var startupMachineMode = OutputPolicy.IsMachineMode(
                o.Output, o.Quiet, !string.IsNullOrWhiteSpace(executeAndQuitCommand));

            void WriteStartupError(string message)
            {
                if (startupMachineMode)
                {
                    var errObj = new
                    {
                        status = "error",
                        error = message,
                    };
                    WriteErrorLine(System.Text.Json.JsonSerializer.Serialize(errObj));
                    return;
                }

                ShellOutput.StandardError.WriteLine(ShellMessageKind.Error, message);
            }

            if (o.StartLspServer || o.LspStdio)
            {
#if COSMOSDBSHELL_NO_MCP_LSP
                WriteStartupError(MessageService.GetString("error-lsp-not-included"));
                Environment.ExitCode = ShellExitCode.UsageError;
                return;
#else
                // Already handled above, but keep for completeness
                var server = await LspServer.CreateLanguageServerAsync();
                await server.WaitForExit;
                return;
#endif
            }

#if COSMOSDBSHELL_NO_MCP_LSP
            if (o.McpPort is not null)
            {
                WriteStartupError(MessageService.GetString("error-mcp-not-included"));
                Environment.ExitCode = ShellExitCode.UsageError;
                return;
            }
#endif

            if (o.Container != null && o.Database == null)
            {
                WriteStartupError(MessageService.GetString("error-startup-container-requires-database"));
                Environment.ExitCode = ShellExitCode.UsageError;
                return;
            }

            if (o.Database != null && o.ConnectionString == null)
            {
                WriteStartupError(MessageService.GetString("error-startup-navigation-requires-connect"));
                Environment.ExitCode = ShellExitCode.UsageError;
                return;
            }

            if (o.ClearHistory)
            {
                try
                {
                    ShellInterpreter.Instance.ClearHistory();
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    WriteStartupError(MessageService.GetArgsString("shell-history-clear-error", "message", ex.Message));
                    Environment.ExitCode = ShellExitCode.FromException(ex);
                    return;
                }

                if (!startupMachineMode)
                {
                    ShellInterpreter.WriteLine(MessageService.GetString("shell-hisory_file_deleted"));
                }

                return;
            }

            var colorSystemVal = o.ColorSystem;
            if (startupMachineMode)
            {
                colorSystemVal = 0; // Force NoColors in machine mode
                o.Quiet = true; // Suppress informational messages to keep output clean
            }

            AnsiConsole.Profile.Capabilities.ColorSystem = colorSystemVal switch
            {
                1 => ColorSystem.Standard,
                2 => ColorSystem.TrueColor,
                _ => ColorSystem.NoColors,
            };

            ShellInterpreter.Instance.Options = o;
            ApplyTheme(o.Theme);

            if (startupMachineMode)
            {
                // Safety net for dependency writes through the global Spectre console:
                // machine-mode stdout carries only interpreter results.
                AnsiConsole.Console = AnsiConsole.Create(new AnsiConsoleSettings
                {
                    Ansi = AnsiSupport.No,
                    ColorSystem = ColorSystemSupport.NoColors,
                    Interactive = InteractionSupport.No,
                    Out = new AnsiConsoleOutput(TextWriter.Null),
                });
            }

            // Enable diagnostic logging before connecting so the startup --connect
            // event is captured in the log.
            if (o.EnableDiagnostics)
            {
                ShellInterpreter.Instance.EnableDiagnostics(o.DiagnosticsPath);
            }

            // Enable distributed tracing before any CosmosClient is created so the
            // Azure SDK pipeline emits a sampled W3C traceparent on its requests.
            if (o.EnableTracing)
            {
                tracing = TracingBootstrap.Initialize(o.OtlpEndpoint);
            }

            if (o.ConnectionString != null)
            {
                using var connectTokenSource = ShellInterpreter.UserCancellationTokenSource;
                var connectToken = connectTokenSource.Token;
                try
                {
                    var credentialMethod = ShellInterpreter.ResolveCredentialMethod(o.ConnectVSCodeCredential, o.ConnectAzureCli);
                    await ShellInterpreter.Instance.ConnectAsync(
                        o.ConnectionString,
                        o.ConnectHint,
                        o.ConnectionMode,
                        tenantId: o.ConnectTenant,
                        authorityHost: o.ConnectAuthorityHost,
                        managedIdentityClientId: o.ConnectManagedIdentity,
                        credentialMethod: credentialMethod,
                        subscriptionId: o.ConnectSubscription,
                        resourceGroupName: o.ConnectResourceGroup,
                        token: connectToken);
                }
                catch (OperationCanceledException) when (connectToken.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception ex)
                {
                    Environment.ExitCode = ShellExitCode.FromException(ex);

                    var inMachineMode = OutputPolicy.IsMachineMode(
                        o.Output, o.Quiet, !string.IsNullOrWhiteSpace(o.ExecuteAndQuit));

                    if (!inMachineMode
                        && ConnectCommand.TryGetPrincipalIdFromRbacException(ex, out var id, out var permission))
                    {
                        ConnectCommand.AskForRBacPermissions(id ?? string.Empty, permission ?? string.Empty);
                        return;
                    }

                    if (inMachineMode)
                    {
                        var errObj = new
                        {
                            status = "error",
                            error = ex.Message,
                        };
                        WriteErrorLine(System.Text.Json.JsonSerializer.Serialize(errObj));
                    }
                    else
                    {
                        ShellInterpreter.WriteConnectionError(ex, o.Verbose);
                    }

                    return;
                }
            }

            if (o.Database != null)
            {
                var navigationTokenSource = ShellInterpreter.UserCancellationTokenSource;
                var navigationToken = navigationTokenSource.Token;
                try
                {
                    var navigation = new CdCommand
                    {
                        Database = o.Database,
                        Container = o.Container,
                        Quiet = true,
                    };
                    await navigation.ExecuteAsync(ShellInterpreter.Instance, new CommandState(), string.Empty, navigationToken);
                }
                catch (OperationCanceledException) when (navigationToken.IsCancellationRequested)
                {
                    return;
                }
                catch (CommandException ex)
                {
                    Environment.ExitCode = ShellExitCode.FromException(ex);
                    WriteStartupError(CommandException.GetDisplayMessage(ex));
                    return;
                }
            }

            // Start MCP server if requested
            Task? hostTask = null;

#if !COSMOSDBSHELL_NO_MCP_LSP
            if (o.McpPort is int mcpPort)
            {
                if (mcpPort <= 0)
                {
                    WriteStartupError(MessageService.GetString("mcp-error-invalid-port"));
                    Environment.ExitCode = ShellExitCode.UsageError;
                    return;
                }

                try
                {
                    host = McpServer.CreateHost(o);
                }
                catch (Exception ex)
                {
                    WriteStartupError(MessageService.GetArgsString("mcp-error-creating-server", "message", ex.Message));
                    Environment.ExitCode = ShellExitCode.GeneralFailure;
                    return;
                }

                if (host is IHost mcpHost)
                {
                    ShellInterpreter.Instance.McpPort = mcpPort;
                    hostTask = Task.Run(async () =>
                    {
                        try
                        {
                            var token = CancellationToken.None;
                            await mcpHost.StartAsync(token);
                            await mcpHost.WaitForShutdownAsync(token);
                        }
                        catch (Exception ex)
                        {
                            WriteStartupError(MessageService.GetArgsString("mcp-error-server-failed-start", "message", ex.Message));
                            Environment.ExitCode = ShellExitCode.GeneralFailure;
                        }
                    });
                }
            }
#endif

            if (Console.IsInputRedirected)
            {
                var (state, interrupted) = await ExecuteStartupInputAsync(ShellInterpreter.Instance, Console.In);
                if (state?.IsError == true)
                {
                    Environment.ExitCode = ShellExitCode.FromCommandState(state);
                }

                if (interrupted || (state?.IsError == true && executeAndContinueCommand is null))
                {
                    await StopHostAsync(host, hostTask);

                    return;
                }

                // If user only wants to execute piped script then quit (unless -k / ExecuteAndContinue)
                if (state is not null && executeAndContinueCommand is null && executeAndQuitCommand is null)
                {
                    await StopHostAsync(host, hostTask);

                    return;
                }
            }

            if (explicitCommand is not null)
            {
                var (state, interrupted) = await ExecuteStartupCommandAsync(ShellInterpreter.Instance, explicitCommand);
                if (state.IsError)
                {
                    Environment.ExitCode = ShellExitCode.FromCommandState(state);
                    if (executeAndContinueCommand is null || interrupted)
                    {
                        await StopHostAsync(host, hostTask);

                        return;
                    }
                }

                if (executeAndContinueCommand is not null)
                {
                    await ShellInterpreter.Instance.RunAsync();
                }
            }
            else
            {
                await ShellInterpreter.Instance.RunAsync();
            }

            await StopHostAsync(host, hostTask);
        }
        finally
        {
            ShellInterpreter.Instance.Dispose();
            host?.Dispose();
            tracing?.Dispose();
        }
    }

    private static void WriteVersionHeading()
    {
        var assembly = typeof(Program).Assembly;
        var product = assembly.GetCustomAttribute<AssemblyProductAttribute>()?.Product;
        if (string.IsNullOrEmpty(product))
        {
            product = assembly.GetName().Name ?? "CosmosDBShell";
        }

        var version = ShellInterpreter.GetDisplayVersion(assembly);
        var commit = ShellInterpreter.GetDisplayCommit(assembly);
        var heading = string.IsNullOrEmpty(commit)
            ? $"{product} {version}"
            : $"{product} {version} ({commit})";
        ShellInterpreter.Instance.Output.WriteResult(heading);
    }

    private static async Task StopHostAsync(IDisposable? host, Task? hostTask)
    {
#if !COSMOSDBSHELL_NO_MCP_LSP
        if (host is IHost mcpHost)
        {
            await mcpHost.StopAsync();
        }
#endif

        if (hostTask != null)
        {
#pragma warning disable VSTHRD003 // hostTask is created by this process via Task.Run for the MCP host loop.
            await hostTask;
#pragma warning restore VSTHRD003
        }
    }

    /// <summary>
    /// Pre-processes argv before <see cref="System.CommandLine"/> sees it:
    ///   1. Translates Windows-style <c>/c</c>/<c>/k</c> switches into their
    ///      POSIX equivalents (<c>-c</c>/<c>-k</c>).
    ///   2. Once <c>-c</c> or <c>-k</c> is encountered, the rest of the
    ///      command line is collapsed into a single string value, so users
    ///      don't have to quote multi-word commands:
    ///         CosmosDBShell -c help mkitem
    ///      becomes
    ///         CosmosDBShell -c "help mkitem"
    ///      App-level options must therefore come before <c>-c</c>/<c>-k</c>.
    /// </summary>
    internal static string[] NormalizeArguments(string[] args)
    {
        var result = new List<string>(args.Length);

        for (int index = 0; index < args.Length; index++)
        {
            var argument = args[index];

            // Translate /c, /k, /C, /K to -c / -k early so all later checks
            // can treat them uniformly.
            if (argument is "/c" or "/C")
            {
                argument = "-c";
            }
            else if (argument is "/k" or "/K")
            {
                argument = "-k";
            }

            if (argument is "-c" or "-k")
            {
                result.Add(argument);
                if (index + 1 < args.Length)
                {
                    result.Add(string.Join(' ', args.Skip(index + 1)));
                }

                return [.. result];
            }

            result.Add(argument);
        }

        return [.. result];
    }

    /// <summary>
    /// Returns the argv prefix that precedes the first <c>-c</c> / <c>-k</c>
    /// (already normalized from <c>/c</c>, <c>/k</c>). Anything from the
    /// command marker onward is the consume-rest command tail and must not
    /// be inspected for app-level flags such as <c>--help</c>, <c>--version</c>,
    /// <c>--lsp</c>, or <c>--stdio</c>.
    /// </summary>
    internal static string[] TakePreCommandArgs(string[] args)
    {
        for (int index = 0; index < args.Length; index++)
        {
            if (args[index] is "-c" or "-k")
            {
                return args.Take(index).ToArray();
            }
        }

        return args;
    }

    internal static (RootCommand Command, OptionMap Map) BuildRootCommand()
    {
        var colorSystem = new Option<int>("--color-system", "--cs")
        {
            DefaultValueFactory = _ => 2,
            Description = MessageService.GetString("help-ColorSystem"),
        };

        var output = new Option<string?>("--output", "-o")
        {
            CustomParser = argResult =>
            {
                if (argResult.Tokens.Count == 0)
                {
                    return null;
                }

                var token = argResult.Tokens[0].Value;
                if (OutputFormats.TryParse(token, out var format))
                {
                    return format switch
                    {
                        OutputFormat.JSon => "json",
                        OutputFormat.CSV => "csv",
                        OutputFormat.Table => "table",
                        _ => "user",
                    };
                }

                argResult.AddError(MessageService.GetString(
                    "error-invalid_output_format",
                    new Dictionary<string, object> { { "format", token } }));
                return null;
            },
            Description = MessageService.GetString("help-OutputFormat"),
        };
        var quiet = new Option<bool>("--quiet", "-q")
        {
            Description = MessageService.GetString("help-Quiet"),
        };

        var executeAndQuit = new Option<string?>("-c") { Description = MessageService.GetString("help-ExecuteAndQuit") };
        var executeAndContinue = new Option<string?>("-k") { Description = MessageService.GetString("help-ExecuteAndContinue") };

        var clearHistory = new Option<bool>("--clear-history", "--clearhistory")
        {
            Description = MessageService.GetString("help-ClearHistory"),
        };
        var connectionString = new Option<string?>("--connect") { Description = MessageService.GetString("help-ConnectionString") };

        var connectionMode = new Option<ConnectionMode?>("--connect-mode")
        {
            CustomParser = argResult =>
            {
                if (argResult.Tokens.Count == 0)
                {
                    return null;
                }

                var token = argResult.Tokens[0].Value;
                if (Enum.TryParse<ConnectionMode>(token, ignoreCase: true, out var mode))
                {
                    return mode;
                }

                argResult.AddError(MessageService.GetArgsString(
                    "help-error-BadFormatConversionError2",
                    "option",
                    "--connect-mode"));
                return null;
            },
            Description = MessageService.GetString("help-ConnectionMode"),
        };

        var connectTenant = new Option<string?>("--connect-tenant") { Description = MessageService.GetString("help-ConnectTenant") };
        var connectHint = new Option<string?>("--connect-hint") { Description = MessageService.GetString("help-ConnectHint") };
        var connectAuthorityHost = new Option<string?>("--connect-authority-host") { Description = MessageService.GetString("help-ConnectAuthorityHost") };
        var connectManagedIdentity = new Option<string?>("--connect-managed-identity") { Description = MessageService.GetString("help-ConnectManagedIdentity") };
        var connectSubscription = new Option<string?>("--connect-subscription") { Description = MessageService.GetString("help-ConnectSubscription") };
        var connectResourceGroup = new Option<string?>("--connect-resource-group") { Description = MessageService.GetString("help-ConnectResourceGroup") };
        var connectVSCodeCredential = new Option<bool>("--connect-vscode-credential")
        {
            Description = MessageService.GetString("help-ConnectVSCodeCredential"),
            Hidden = true,
        };
        var connectAzureCli = new Option<bool>("--connect-azure-cli") { Description = MessageService.GetString("help-ConnectAzureCli") };
        var database = new Option<string?>("--database") { Description = MessageService.GetString("help-StartupDatabase") };
        var container = new Option<string?>("--container") { Description = MessageService.GetString("help-StartupContainer") };

        var mcpPort = new Option<int?>("--mcp")
        {
            Description = MessageService.GetString("help-McpPort"),
            Arity = ArgumentArity.ZeroOrOne,
        };

        var startLspServer = new Option<bool>("--lsp") { Description = MessageService.GetString("help-EnableLspServer") };
        var lspStdio = new Option<bool>("--stdio")
        {
            Description = MessageService.GetString("help-EnableLspServer"),
            Hidden = true,
        };
        var verbose = new Option<bool>("--verbose") { Description = MessageService.GetString("help-Verbose") };
        var theme = new Option<string?>("--theme") { Description = MessageService.GetString("help-Theme") };
        var diagnostics = new Option<string?>("--diagnostics")
        {
            Description = MessageService.GetString("help-Diagnostics"),
            Arity = ArgumentArity.ZeroOrOne,
        };

        var otel = new Option<string?>("--otel")
        {
            Description = MessageService.GetString("help-Otel"),
            Arity = ArgumentArity.ZeroOrOne,
        };

        var root = new RootCommand("Cosmos DB Shell")
        {
            Options =
            {
            output,
            quiet,
            colorSystem,
            executeAndQuit,
            executeAndContinue,
            clearHistory,
            connectionString,
            connectionMode,
            connectTenant,
            connectHint,
            connectAuthorityHost,
            connectManagedIdentity,
            connectSubscription,
            connectResourceGroup,
            connectVSCodeCredential,
            connectAzureCli,
            database,
            container,
            mcpPort,
            startLspServer,
            lspStdio,
            verbose,
            theme,
            diagnostics,
            otel,
            },
        };

        // Startup help/version are handled before parsing, not by built-in actions.
        foreach (var option in root.Options.Where(option => option is System.CommandLine.Help.HelpOption or VersionOption).ToArray())
        {
            root.Options.Remove(option);
        }

        var map = new OptionMap(
            output,
            quiet,
            colorSystem,
            executeAndQuit,
            executeAndContinue,
            clearHistory,
            connectionString,
            connectionMode,
            connectTenant,
            connectHint,
            connectAuthorityHost,
            connectManagedIdentity,
            connectSubscription,
            connectResourceGroup,
            connectVSCodeCredential,
            connectAzureCli,
            database,
            container,
            mcpPort,
            startLspServer,
            lspStdio,
            verbose,
            theme,
            diagnostics,
            otel);

        return (root, map);
    }

    internal static IReadOnlyList<string> GetParseErrorMessages(System.CommandLine.ParseResult result)
    {
        var messages = result.UnmatchedTokens.Select(arg => arg.StartsWith('-')
            ? MessageService.GetArgsString("help-error-UnknownOptionError", "option", arg)
            : MessageService.GetArgsString("help-error-UnknownArgumentError", "argument", arg)).ToList();
        foreach (var error in result.Errors)
        {
            var option = error.SymbolResult as OptionResult ?? error.SymbolResult?.Parent as OptionResult;
            if (option != null)
            {
                messages.Add(option.Tokens.Count == 0 && option.Option.Arity.MinimumNumberOfValues > 0
                    ? MessageService.GetArgsString("help-error-MissingValueOptionError", "option", option.Option.Name)
                    : option.Option.ValueType != typeof(string)
                        ? MessageService.GetArgsString("help-error-BadFormatConversionError2", "option", option.Option.Name)
                        : error.Message);
            }
            else if (error.SymbolResult is not System.CommandLine.Parsing.CommandResult || result.UnmatchedTokens.Count == 0)
            {
                messages.Add(error.Message);
            }
        }

        return messages;
    }

    private static void WriteErrorLine(string message)
    {
        ShellOutput.StandardError.WriteLine(ShellMessageKind.Error, message);
    }

    private static string BuildHelpText()
    {
        var (rootCommand, map) = BuildRootCommand();
        var product = (typeof(Program).Assembly.GetName().Name ?? "CosmosDBShell").ToLowerInvariant();

        // Per-option value placeholder shown after the alias list.
        var placeholders = new Dictionary<System.CommandLine.Option, string>
        {
            [map.ExecuteAndQuit] = "<command>...",
            [map.ExecuteAndContinue] = "<command>...",
            [map.ColorSystem] = "<n>",
            [map.ConnectionString] = "<endpoint>",
            [map.ConnectionMode] = "<direct|gateway>",
            [map.ConnectTenant] = "<id>",
            [map.ConnectHint] = "<hint>",
            [map.ConnectAuthorityHost] = "<url>",
            [map.ConnectManagedIdentity] = "<id>",
            [map.ConnectSubscription] = "<id>",
            [map.ConnectResourceGroup] = "<name>",
            [map.Database] = "<id>",
            [map.Container] = "<id>",
            [map.McpPort] = "[<port>]",
            [map.Theme] = "<name>",
            [map.Diagnostics] = "[<path>]",
            [map.Otel] = "[<endpoint>]",
        };

        var rows = new List<(string Label, string? Description)>();
        foreach (var option in rootCommand.Options)
        {
            if (option.Hidden || option is System.CommandLine.Help.HelpOption or VersionOption)
            {
                continue;
            }

            var label = string.Join(", ", new[] { option.Name }.Concat(option.Aliases));
            if (placeholders.TryGetValue((System.CommandLine.Option)option, out var placeholder))
            {
                label = $"{label} {placeholder}";
            }

            rows.Add((label, option.Description));
        }

        // --help / --version are intercepted before parsing, so they are not
        // declared as Option<T>. Surface them in the rendered help so users
        // can discover them.
        rows.Add(("--help, -h, -?", MessageService.GetString("help-HelpOptionDescription")));
        rows.Add(("--version", MessageService.GetString("help-VersionOptionDescription")));

        var width = rows.Max(r => r.Label.Length);

        var builder = new System.Text.StringBuilder();
        builder.AppendLine(MessageService.GetString("help-UsageHeadingText"));
        builder.AppendLine("  " + MessageService.GetArgsString("help-UsageSynopsis", "command", product));
        builder.AppendLine();
        builder.AppendLine(MessageService.GetString("help-OptionsHeadingText"));
        foreach (var (label, description) in rows)
        {
            builder.AppendLine($"  {label.PadRight(width)}  {description}");
        }

        builder.AppendLine();
        builder.AppendLine(MessageService.GetString("help-NotesHeadingText"));
        builder.AppendLine("  " + MessageService.GetString("help-CommandTailNote"));

        return builder.ToString();
    }

    /// <summary>
    /// Resolves the requested theme profile and applies it via <see cref="Theme.Apply"/>.
    /// Resolution order: explicit <c>--theme</c> flag, then <c>COSMOSDB_SHELL_THEME</c>
    /// environment variable, then the built-in default. Unknown names emit a warning
    /// and fall back to the default profile.
    /// </summary>
    private static void ApplyTheme(string? themeFromCli)
    {
        // Always scan the user themes directory so file-loaded themes are visible
        // to --theme, the COSMOSDB_SHELL_THEME env var, and the in-shell `theme`
        // command. Failures are surfaced as warnings, never fatal.
        var registry = ThemeRegistry.Instance;
        registry.ResetToBuiltIns();
        registry.LoadFromDirectory(ThemeFile.DefaultUserThemesDirectory());
        foreach (var warning in registry.Warnings)
        {
            ShellInterpreter.Instance.Output.WriteLine(ShellMessageKind.Warning, warning);
        }

        var requested = !string.IsNullOrWhiteSpace(themeFromCli)
            ? themeFromCli
            : Environment.GetEnvironmentVariable("COSMOSDB_SHELL_THEME");

        if (string.IsNullOrWhiteSpace(requested))
        {
            return;
        }

        if (!ThemeProfiles.TryGet(requested, out var profile))
        {
            ShellInterpreter.Instance.Output.WriteLine(ShellMessageKind.Warning, MessageService.GetArgsString(
                "warning-unknown-theme",
                "name",
                requested,
                "themes",
                string.Join(", ", registry.All.Keys)));
        }

        Theme.Apply(profile);
    }

    public class CosmosShellOptions
    {
        public string? Output { get; set; }

        public bool Quiet { get; set; }

        public int ColorSystem { get; set; } = 2;

        public string? ExecuteAndQuit { get; set; }

        public string? ExecuteAndContinue { get; set; }

        public bool ClearHistory { get; set; }

        public string? ConnectionString { get; set; }

        public ConnectionMode? ConnectionMode { get; set; }

        public string? ConnectTenant { get; set; }

        public string? ConnectHint { get; set; }

        public string? ConnectAuthorityHost { get; set; }

        public string? ConnectManagedIdentity { get; set; }

        public string? ConnectSubscription { get; set; }

        public string? ConnectResourceGroup { get; set; }

        public bool ConnectVSCodeCredential { get; set; }

        public bool ConnectAzureCli { get; set; }

        public string? Database { get; set; }

        public string? Container { get; set; }

        public int? McpPort { get; set; }

        public bool StartLspServer { get; set; }

        public bool LspStdio { get; set; }

        public bool Verbose { get; set; }

        public string? Theme { get; set; }

        public bool EnableDiagnostics { get; set; }

        public string? DiagnosticsPath { get; set; }

        public bool EnableTracing { get; set; }

        public string? OtlpEndpoint { get; set; }
    }

    internal sealed record OptionMap(
        Option<string?> Output,
        Option<bool> Quiet,
        Option<int> ColorSystem,
        Option<string?> ExecuteAndQuit,
        Option<string?> ExecuteAndContinue,
        Option<bool> ClearHistory,
        Option<string?> ConnectionString,
        Option<ConnectionMode?> ConnectionMode,
        Option<string?> ConnectTenant,
        Option<string?> ConnectHint,
        Option<string?> ConnectAuthorityHost,
        Option<string?> ConnectManagedIdentity,
        Option<string?> ConnectSubscription,
        Option<string?> ConnectResourceGroup,
        Option<bool> ConnectVSCodeCredential,
        Option<bool> ConnectAzureCli,
        Option<string?> Database,
        Option<string?> Container,
        Option<int?> McpPort,
        Option<bool> StartLspServer,
        Option<bool> LspStdio,
        Option<bool> Verbose,
        Option<string?> Theme,
        Option<string?> Diagnostics,
        Option<string?> Otel);
}
