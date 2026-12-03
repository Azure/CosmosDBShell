//------------------------------------------------------------
// Copyright (c) Microsoft Corporation.  All rights reserved.
//------------------------------------------------------------

namespace Azure.Data.Cosmos.Shell.Commands;

using System.Linq;
using System.Reflection;
using System.Text;
using Azure.Data.Cosmos.Shell.Core;
using Azure.Data.Cosmos.Shell.Parser;
using Azure.Data.Cosmos.Shell.Util;
using RadLine;
using Spectre.Console;
using static System.Net.Mime.MediaTypeNames;
using static Azure.Data.Cosmos.Shell.Core.ShellInterpreter;

[CosmosCommand("help")]
[CosmosExample("help", DescriptionKey = "command-help-example-1")]
[CosmosExample("help query", DescriptionKey = "command-help-example-2")]
[CosmosExample("help --details", DescriptionKey = "command-help-example-3")]
[CosmosExample("help shortcuts", DescriptionKey = "command-help-example-4")]
internal class HelpCommand : CosmosCommand
{
    private const int ARGPADDING = 20;
    private const string INDENT = "  ";
    private const string ShortcutsTopic = "shortcuts";

    [CosmosOption("details", "d")]
    public bool Details { get; init; }

    // Disable styling / panels / colors for script or limited terminals
    [CosmosOption("plain", "no-style")]
    public bool Plain { get; init; }

    [CosmosParameter("command", IsRequired = false)]
    public string? Command { get; init; }

    public static CommandState PrintCommandHelp(string cmdStr, CommandRunner app, bool plain)
    {
        // Try command first
        if (!app.Commands.TryGetValue(cmdStr, out var cmd))
        {
            // If not a command, try statements
            var stmtInfo = EnumerateStatementHelp()
                .FirstOrDefault(s => s.Name.Equals(cmdStr, StringComparison.OrdinalIgnoreCase));

            if (stmtInfo.Name != null)
            {
                // Found a statement help entry
                var stmtJson = new Dictionary<string, object>
                {
                    ["statement"] = stmtInfo.Name,
                    ["key"] = stmtInfo.Key,
                    ["description"] = stmtInfo.Description ?? string.Empty,
                    ["syntax"] = stmtInfo.Syntax ?? string.Empty,
                    ["example"] = stmtInfo.Example ?? string.Empty,
                };

                var jsonElementStmt = System.Text.Json.JsonSerializer.SerializeToElement(stmtJson);
                var stmtState = new CommandState
                {
                    Result = new ShellJson(jsonElementStmt),
                    RenderUser = () => PrintSingleStatementHelp(stmtInfo, plain),
                };
                return stmtState;
            }

            if (cmdStr.Equals(ShortcutsTopic, StringComparison.OrdinalIgnoreCase))
            {
                var shortcutsJson = new Dictionary<string, object>
                {
                    ["topic"] = ShortcutsTopic,
                    ["description"] = MessageService.GetString("help-topic-shortcuts-description"),
                    ["keyboardShortcuts"] = EnumerateKeyboardShortcuts()
                        .Select(shortcut => new Dictionary<string, string>
                        {
                            ["group"] = shortcut.Group,
                            ["shortcut"] = shortcut.Shortcut,
                            ["description"] = shortcut.Description,
                        }).ToList(),
                    ["historySearch"] = MessageService.GetString("help-keyboard-search-note"),
                };

                return new CommandState
                {
                    Result = new ShellJson(System.Text.Json.JsonSerializer.SerializeToElement(shortcutsJson)),
                    RenderUser = () => PrintKeyboardShortcuts(plain),
                };
            }

            // Neither command, statement, nor help topic
            throw CommandException.Usage("help", MessageService.GetString("error-command-not-found", MessageService.Args("command", cmdStr)));
        }

        if (cmd == null)
        {
            return new CommandState();
        }

        var mcpRestriction = cmd.McpRestrictionDescription;
        Action renderUser = () =>
        {
            if (plain)
            {
                // Plain output (no colors, no panels)
                if (!string.IsNullOrEmpty(cmd.Description))
                {
                    ShellInterpreter.Instance.Output.WriteLine(ShellMessageKind.Result, cmd.Description);
                }

                ShellInterpreter.Instance.Output.WriteLine(ShellMessageKind.Result);
                ShellInterpreter.Instance.Output.WriteLine(ShellMessageKind.Result, MessageService.GetString("help-usage", new System.Collections.Generic.Dictionary<string, object> { ["command"] = cmd.CommandName }) + " " + BuildPlainUsage(cmd));
                ShellInterpreter.Instance.Output.WriteLine(ShellMessageKind.Result);

                if (cmd.Aliases.Count > 0)
                {
                    ShellInterpreter.Instance.Output.WriteLine(ShellMessageKind.Result, $"{MessageService.GetString("help-aliases")} {string.Join(", ", cmd.Aliases)}");
                    ShellInterpreter.Instance.Output.WriteLine(ShellMessageKind.Result);
                }

                if (cmd.Parameters.Count > 0)
                {
                    ShellInterpreter.Instance.Output.WriteLine(ShellMessageKind.Result, MessageService.GetString("help-arguments"));
                    foreach (var p in cmd.Parameters)
                    {
                        var name = p.Name.FirstOrDefault() ?? string.Empty;
                        ShellInterpreter.Instance.Output.Write(ShellMessageKind.Result, "  ");
                        ShellInterpreter.Instance.Output.Write(ShellMessageKind.Result, p.IsRequired ? name : $"[{name}]");
                        ShellInterpreter.Instance.Output.Write(ShellMessageKind.Result, " ");
                        var desc = p.GetDescription(cmd.CommandName) ?? string.Empty;
                        if (!p.IsRequired)
                        {
                            ShellInterpreter.Instance.Output.Write(ShellMessageKind.Result, $"{MessageService.GetString("help-optional")} ");
                        }

                        ShellInterpreter.Instance.Output.WriteLine(ShellMessageKind.Result, desc);
                    }

                    ShellInterpreter.Instance.Output.WriteLine(ShellMessageKind.Result);
                }

                if (cmd.Options.Count > 0)
                {
                    ShellInterpreter.Instance.Output.WriteLine(ShellMessageKind.Result, MessageService.GetString("help-options"));
                    foreach (var opt in cmd.Options)
                    {
                        var names = string.Join(", ", opt.Name.Select(n => "-" + n));
                        var desc = opt.GetDescription(cmd.CommandName) ?? string.Empty;
                        ShellInterpreter.Instance.Output.WriteLine(ShellMessageKind.Result, $"  {names} {desc}");
                    }

                    ShellInterpreter.Instance.Output.WriteLine(ShellMessageKind.Result);
                }

                // Use shared examples collection to avoid shadowing
                var plainExamples = cmd.ExamplesWithDescriptions;
                if (plainExamples.Count > 0)
                {
                    ShellInterpreter.Instance.Output.WriteLine(ShellMessageKind.Result, MessageService.GetString("help-examples"));
                    for (int i = 0; i < plainExamples.Count; i++)
                    {
                        var (ex, desc) = plainExamples[i];
                        if (!string.IsNullOrEmpty(desc))
                        {
                            ShellInterpreter.Instance.Output.WriteLine(ShellMessageKind.Result, $"  {i + 1}. {desc}");
                            ShellInterpreter.Instance.Output.WriteLine(ShellMessageKind.Result, $"     {ex}");
                        }
                        else
                        {
                            ShellInterpreter.Instance.Output.WriteLine(ShellMessageKind.Result, $"  {i + 1}. {ex}");
                        }
                    }
                }
            }
            else
            {
                // Styled output
                if (!string.IsNullOrEmpty(cmd.Description))
                {
                    ShellInterpreter.Instance.Output.MarkupLine(ShellMessageKind.Result, $"{INDENT}{Theme.FormatHelpHeader(cmd.Description)}");
                }

                if (cmd.Aliases.Count > 0)
                {
                    ShellInterpreter.Instance.Output.MarkupLine(ShellMessageKind.Result, $"{INDENT}[dim]{Markup.Escape(MessageService.GetString("help-aliases"))} {Markup.Escape(string.Join(", ", cmd.Aliases))}[/]");
                }

                ShellInterpreter.Instance.Output.WriteLine(ShellMessageKind.Result);
                WriteSectionHeader(MessageService.GetString("help-usage-heading"));
                ShellInterpreter.Instance.Output.Markup(ShellMessageKind.Result, INDENT + Theme.FormatCommand(cmd.CommandName) + " ");
            }

            if (!plain && cmd?.Options != null)
            {
                foreach (var p in cmd.Options)
                {
                    ShellInterpreter.Instance.Output.Markup(ShellMessageKind.Result, INDENT + "[[" + Theme.FormatHelpName("-" + (p.Name.FirstOrDefault() ?? string.Empty)));

                    if (!p.PropertyInfo.PropertyType.IsAssignableFrom(typeof(bool)))
                    {
                        ShellInterpreter.Instance.Output.Markup(ShellMessageKind.Result, $" [dim]{MessageService.GetString("help-arg")}[/]");
                    }

                    ShellInterpreter.Instance.Output.Markup(ShellMessageKind.Result, "]] ");
                }
            }

            if (!plain && cmd?.Parameters != null)
            {
                foreach (var p in cmd.Parameters)
                {
                    var name = p.Name.FirstOrDefault();
                    if (name == null)
                    {
                        continue;
                    }

                    if (p.IsRequired)
                    {
                        ShellInterpreter.Instance.Output.Markup(ShellMessageKind.Result, INDENT + Theme.FormatHelpName(name) + " ");
                    }
                    else
                    {
                        ShellInterpreter.Instance.Output.Markup(ShellMessageKind.Result, INDENT + "[[" + Theme.FormatHelpName(name) + "]] ");
                    }
                }

                ShellInterpreter.Instance.Output.WriteLine(ShellMessageKind.Result);
                ShellInterpreter.Instance.Output.WriteLine(ShellMessageKind.Result);

                if (cmd.Parameters.Count > 0)
                {
                    WriteSectionHeader(MessageService.GetString("help-arguments-heading"));

                    var table = new Table()
                        .Border(TableBorder.None)
                        .HideHeaders()
                        .AddColumn(new TableColumn("Name").Width(ARGPADDING))
                        .AddColumn(new TableColumn("Description"));

                    foreach (var p in cmd.Parameters)
                    {
                        var paramName = p.Name.FirstOrDefault() ?? string.Empty;
                        var nameDisplay = !p.IsRequired
                            ? "[[" + Theme.FormatHelpName(paramName) + "]]"
                            : Theme.FormatHelpName(paramName);

                        var descDisplay = string.Empty;
                        if (!p.IsRequired)
                        {
                            descDisplay += $"[italic dim]{MessageService.GetString("help-optional")}[/] ";
                        }

                        var argHelp = p.GetDescription(cmd.CommandName);
                        if (!string.IsNullOrEmpty(argHelp))
                        {
                            descDisplay += Theme.FormatHelpDescription(argHelp);
                        }
                        else
                        {
                            descDisplay += Theme.FormatError(MessageService.GetString("error")) + " " + Theme.FormatHelpDescription(MessageService.GetString("help-description-not-found"));
                        }

                        table.AddRow(INDENT + nameDisplay, descDisplay);
                    }

                    ShellInterpreter.Instance.Output.Render(ShellMessageKind.Result, table);
                    ShellInterpreter.Instance.Output.WriteLine(ShellMessageKind.Result);
                }
            }

            if (!plain && cmd?.Options.Count > 0)
            {
                WriteSectionHeader(MessageService.GetString("help-options-heading"));

                var table = new Table()
                    .Border(TableBorder.None)
                    .HideHeaders()
                    .AddColumn(new TableColumn("Name").Width(ARGPADDING))
                    .AddColumn(new TableColumn("Description"));

                foreach (var p in cmd.Options)
                {
                    StringBuilder sb = new();
                    foreach (var n in p.Name)
                    {
                        if (sb.Length > 0)
                        {
                            sb.Append(", ");
                        }

                        sb.Append('-');
                        sb.Append(n);
                    }

                    var argHelp = p.GetDescription(cmd.CommandName);
                    var descDisplay = !string.IsNullOrEmpty(argHelp)
                        ? Theme.FormatHelpDescription(argHelp)
                        : Theme.FormatError(MessageService.GetString("error")) + " " + Theme.FormatHelpDescription(MessageService.GetString("help-description-not-found"));

                    table.AddRow(INDENT + Theme.FormatHelpName(sb.ToString()), descDisplay);
                }

                ShellInterpreter.Instance.Output.Render(ShellMessageKind.Result, table);
            }

            var examples = cmd?.ExamplesWithDescriptions;
            if (!plain && examples != null && examples.Count > 0)
            {
                ShellInterpreter.Instance.Output.WriteLine(ShellMessageKind.Result);
                WriteSectionHeader(MessageService.GetString("help-examples-heading"));
                for (int i = 0; i < examples.Count; i++)
                {
                    var (example, description) = examples[i];
                    if (!string.IsNullOrWhiteSpace(description))
                    {
                        ShellInterpreter.Instance.Output.MarkupLine(ShellMessageKind.Result, INDENT + $"{Theme.FormatHelpAccent("\u25b6")} {i + 1}. {Theme.FormatHelpDescription(description)}");
                    }
                    else
                    {
                        ShellInterpreter.Instance.Output.MarkupLine(ShellMessageKind.Result, INDENT + $"{Theme.FormatHelpAccent("\u25b6")} {i + 1}.");
                    }

                    var parser = new StatementParser(example);
                    Statement? statement = null;
                    try
                    {
                        statement = parser.ParseStatement();
#pragma warning disable CZ0001 // Empty Catch Clause
                    }
                    catch
                    {
                        // Ignore parse errors for highlighting purposes
                    }
#pragma warning restore CZ0001 // Empty Catch Clause

                    string highlighted;
                    if (statement != null)
                    {
                        var highlighter = new HighlightingVisitor(example, ShellInterpreter.Instance);
                        statement.Accept(highlighter);
                        highlighted = highlighter.GetResult();
                    }
                    else
                    {
                        highlighted = Markup.Escape(example);
                    }

                    var panel = new Panel(highlighted)
                    {
                        Border = BoxBorder.None,
                        Padding = new Padding(4, 0, 0, 0),
                    };
                    ShellInterpreter.Instance.Output.Render(ShellMessageKind.Result, panel);

                    if (i < examples.Count - 1)
                    {
                        ShellInterpreter.Instance.Output.WriteLine(ShellMessageKind.Result);
                    }
                }
            }

            if (mcpRestriction is not null)
            {
                ShellInterpreter.Instance.Output.WriteLine(ShellMessageKind.Result);
                ShellInterpreter.Instance.Output.WriteLine(ShellMessageKind.Result, INDENT + mcpRestriction);
            }
        };

        var commandState = new CommandState();

        var helpJson = new Dictionary<string, object>
        {
            ["command"] = cmd?.CommandName ?? string.Empty,
            ["description"] = cmd?.Description ?? string.Empty,
            ["aliases"] = cmd?.Aliases.ToList() ?? [],
            ["additionalDescriptionForMcp"] = cmd?.McpDescription ?? string.Empty,
        };

        var parameters = new List<Dictionary<string, object>>();
        if (cmd != null)
        {
            foreach (var p in cmd.Parameters)
            {
                var paramInfo = new Dictionary<string, object>
                {
                    ["name"] = p.Name.FirstOrDefault() ?? string.Empty,
                    ["description"] = p.GetDescription(cmd.CommandName) ?? string.Empty,
                    ["required"] = p.IsRequired,
                };
                parameters.Add(paramInfo);
            }
        }

        helpJson["parameters"] = parameters;

        var options = new List<Dictionary<string, object>>();
        if (cmd != null)
        {
            foreach (var opt in cmd.Options)
            {
                var optInfo = new Dictionary<string, object>
                {
                    ["names"] = opt.Name,
                    ["description"] = opt.GetDescription(cmd.CommandName) ?? string.Empty,
                };
                options.Add(optInfo);
            }
        }

        helpJson["options"] = options;

        if (mcpRestriction is not null)
        {
            helpJson["isRestricted"] = mcpRestriction;
            helpJson["mcpConfirmable"] = cmd!.McpConfirmable;
        }

        // Add statements JSON (for parity)
        var statementsJson = new List<Dictionary<string, object>>();
        foreach (var info in EnumerateStatementHelp())
        {
            statementsJson.Add(new Dictionary<string, object>
            {
                ["name"] = info.Name,
                ["key"] = info.Key,
                ["description"] = info.Description ?? string.Empty,
                ["syntax"] = info.Syntax ?? string.Empty,
                ["example"] = info.Example ?? string.Empty,
            });
        }

        helpJson["statements"] = statementsJson;

        var jsonElement = System.Text.Json.JsonSerializer.SerializeToElement(helpJson);
        commandState.Result = new ShellJson(jsonElement);
        commandState.RenderUser = renderUser;
        return commandState;
    }

    public override Task<CommandState> ExecuteAsync(ShellInterpreter shell, CommandState commandState, string commandText, CancellationToken token)
    {
        var app = ShellInterpreter.Instance.App;

        if (!string.IsNullOrEmpty(this.Command))
        {
            var state = HelpCommand.PrintCommandHelp(this.Command, app, this.Plain);
            return Task.FromResult(state);
        }

        var allCommandsHelp = new Dictionary<string, object>
        {
            ["help"] = MessageService.GetString("help-list-of-available-commands"),
        };

        var commands = new List<Dictionary<string, object>>();
        foreach (var cmd in EnumeratePrimaryCommands(app))
        {
            var cmdInfo = new Dictionary<string, object>
            {
                ["command"] = cmd.CommandName,
                ["description"] = cmd.Description ?? string.Empty,
            };

            if (!string.IsNullOrEmpty(cmd.McpDescription))
            {
                cmdInfo["mcpDescription"] = cmd.McpDescription;
            }

            if (cmd.McpRestricted)
            {
                cmdInfo["mcpRestricted"] = true;
                cmdInfo["mcpConfirmable"] = cmd.McpConfirmable;
            }

            var parameterNames = cmd.Parameters.Select(p => p.Name.FirstOrDefault() ?? string.Empty).Where(n => !string.IsNullOrEmpty(n)).ToList();
            if (parameterNames.Count > 0)
            {
                cmdInfo["parameters"] = parameterNames;
            }

            var optionNames = cmd.Options.SelectMany(o => o.Name).ToList();
            if (optionNames.Count > 0)
            {
                cmdInfo["options"] = optionNames;
            }

            commands.Add(cmdInfo);
        }

        allCommandsHelp["commands"] = commands;

        var statementsJson = new List<Dictionary<string, object>>();
        foreach (var info in EnumerateStatementHelp())
        {
            statementsJson.Add(new Dictionary<string, object>
            {
                ["name"] = info.Name,
                ["key"] = info.Key,
                ["description"] = info.Description ?? string.Empty,
                ["syntax"] = info.Syntax ?? string.Empty,
                ["example"] = info.Example ?? string.Empty,
            });
        }

        allCommandsHelp["statements"] = statementsJson;
        allCommandsHelp["topics"] = new List<Dictionary<string, string>>
        {
            new()
            {
                ["topic"] = ShortcutsTopic,
                ["description"] = MessageService.GetString("help-topic-shortcuts-description"),
            },
        };

        var jsonElement = System.Text.Json.JsonSerializer.SerializeToElement(allCommandsHelp);
        commandState.Result = new ShellJson(jsonElement);
        commandState.RenderUser = () => this.RenderCommandList(app);

        return Task.FromResult(commandState);
    }

    private static IEnumerable<CommandFactory> EnumeratePrimaryCommands(CommandRunner app)
    {
        return app.Commands.Values
            .DistinctBy(c => c.CommandName)
            .OrderBy(c => c.CommandName);
    }

    private static (string Group, string Shortcut, string Description)[] EnumerateKeyboardShortcuts()
    {
        var history = MessageService.GetString("help-keyboard-group-history");
        var cursor = MessageService.GetString("help-keyboard-group-cursor");
        var editing = MessageService.GetString("help-keyboard-group-editing");
        var shell = MessageService.GetString("help-keyboard-group-shell");
        return
        [
            (history, "Up / Down", MessageService.GetString("help-keyboard-history")),
            (history, "Ctrl+P / Ctrl+N", MessageService.GetString("help-keyboard-history")),
            (history, "Ctrl+R", MessageService.GetString("help-keyboard-search-backward")),
            (history, "Ctrl+S", MessageService.GetString("help-keyboard-search-forward")),
            (cursor, "Ctrl+B / Ctrl+F", MessageService.GetString("help-keyboard-move-cursor")),
            (cursor, "Ctrl+A", MessageService.GetString("help-keyboard-start-of-line")),
            (cursor, "Ctrl+E", MessageService.GetString("help-keyboard-end-of-line")),
            (editing, "Tab / Ctrl+Tab", MessageService.GetString("help-keyboard-completion")),
            (editing, "Ctrl+U", MessageService.GetString("help-keyboard-delete-before")),
            (editing, "Ctrl+K", MessageService.GetString("help-keyboard-delete-after")),
            (editing, "Ctrl+W", MessageService.GetString("help-keyboard-delete-word")),
            (editing, "Esc", MessageService.GetString("help-keyboard-clear-line")),
            (shell, "Ctrl+L", MessageService.GetString("help-keyboard-clear-screen")),
            (shell, "Ctrl+C", MessageService.GetString("help-keyboard-interrupt")),
            (shell, "Ctrl+D", MessageService.GetString("help-keyboard-exit")),
        ];
    }

    private static string FormatShortcutKeys(string shortcut)
    {
        var alternatives = shortcut.Split(" / ")
            .Select(keys => string.Join(Theme.FormatMuted("+"), keys.Split('+').Select(Theme.FormatHelpAccent)));
        return string.Join(Theme.FormatMuted(" / "), alternatives);
    }

    private static void PrintKeyboardShortcuts(bool plain)
    {
        var title = MessageService.GetString("help-keyboard-shortcuts");
        var groups = EnumerateKeyboardShortcuts().GroupBy(shortcut => shortcut.Group);
        if (plain)
        {
            ShellInterpreter.WriteLine(title);
            ShellInterpreter.WriteLine(MessageService.GetString("help-keyboard-context"));
            ShellInterpreter.WriteLine();
            foreach (var group in groups)
            {
                ShellInterpreter.WriteLine(group.Key + ":");
                foreach (var shortcut in group)
                {
                    ShellInterpreter.WriteLine($"  {shortcut.Shortcut,-18}{shortcut.Description}");
                }

                ShellInterpreter.WriteLine();
            }

            ShellInterpreter.WriteLine(MessageService.GetString("help-keyboard-search-note"));
            return;
        }

        var headerPanel = new Panel(Theme.FormatHelpHeader(title))
        {
            Border = BoxBorder.Rounded,
            BorderStyle = Theme.GetHelpBorderStyle(),
            Padding = new Padding(1, 0, 1, 0),
        };
        ShellInterpreter.Instance.Output.Render(ShellMessageKind.Result, headerPanel);
        ShellInterpreter.Instance.Output.MarkupLine(ShellMessageKind.Result, INDENT + Theme.FormatHelpDescription(MessageService.GetString("help-keyboard-context")));
        ShellInterpreter.WriteLine();

        foreach (var group in groups)
        {
            WriteSectionHeader(group.Key);
            var table = new Table()
                .Border(TableBorder.None)
                .HideHeaders()
                .AddColumn(new TableColumn("Shortcut").Width(ARGPADDING))
                .AddColumn(new TableColumn("Description"));

            foreach (var shortcut in group)
            {
                table.AddRow(INDENT + FormatShortcutKeys(shortcut.Shortcut), Theme.FormatHelpDescription(shortcut.Description));
            }

            ShellInterpreter.Instance.Output.Render(ShellMessageKind.Result, table);
            ShellInterpreter.WriteLine();
        }

        ShellInterpreter.Instance.Output.MarkupLine(ShellMessageKind.Result, INDENT + Theme.FormatHelpAccent("\u25b6") + " " + Theme.FormatHelpDescription(MessageService.GetString("help-keyboard-search-note")));
        ShellInterpreter.WriteLine();
    }

    private static void PrintHelpTopics(bool plain)
    {
        var title = MessageService.GetString("help-topics");
        var description = MessageService.GetString("help-topic-shortcuts-description");
        if (plain)
        {
            ShellInterpreter.WriteLine(title + ":");
            ShellInterpreter.WriteLine();
            ShellInterpreter.WriteLine($"  {ShortcutsTopic}");
            ShellInterpreter.WriteLine($"    {description}");
            ShellInterpreter.WriteLine();
            return;
        }

        var panel = new Panel(Theme.FormatHelpHeader(title))
        {
            Border = BoxBorder.Rounded,
            BorderStyle = Theme.GetHelpBorderStyle(),
            Padding = new Padding(1, 0, 1, 0),
        };
        ShellInterpreter.Instance.Output.Render(ShellMessageKind.Result, panel);
        ShellInterpreter.WriteLine();

        var table = new Table()
            .Border(TableBorder.None)
            .HideHeaders()
            .AddColumn(new TableColumn("Topic").Width(15))
            .AddColumn(new TableColumn("Description"));
        table.AddRow(INDENT + Theme.FormatHelpAccent(ShortcutsTopic), Theme.FormatHelpDescription(description));

        ShellInterpreter.Instance.Output.Render(ShellMessageKind.Result, table);
        ShellInterpreter.Instance.Output.MarkupLine(ShellMessageKind.Result, INDENT + Theme.FormatMuted(MessageService.GetString("help-topics-hint")));
        ShellInterpreter.WriteLine();
    }

    private static void PrintCommandCategory(string categoryName, List<CommandFactory> commands)
    {
        if (commands.Count == 0)
        {
            return;
        }

        ShellInterpreter.Instance.Output.MarkupLine(ShellMessageKind.Result, INDENT + Theme.FormatHelpHeader(categoryName));
        ShellInterpreter.Instance.Output.WriteLine(ShellMessageKind.Result);

        var table = new Table()
            .Border(TableBorder.None)
            .HideHeaders()
            .AddColumn(new TableColumn("Command").Width(20))
            .AddColumn(new TableColumn("Description"));

        foreach (var cmd in commands)
        {
            table.AddRow(INDENT + Theme.FormatCommand(cmd.CommandName), Theme.FormatHelpDescription(cmd.Description ?? string.Empty));
        }

        ShellInterpreter.Instance.Output.Render(ShellMessageKind.Result, table);
        ShellInterpreter.Instance.Output.WriteLine(ShellMessageKind.Result);
    }

    private static void PrintSingleStatementHelp((string Name, string Key, string? Description, string? Syntax, string? Example) s, bool plain = false)
    {
        if (plain)
        {
            // Plain text output
            if (!string.IsNullOrWhiteSpace(s.Description))
            {
                ShellInterpreter.Instance.Output.WriteLine(ShellMessageKind.Result, s.Description);
            }

            ShellInterpreter.Instance.Output.WriteLine(ShellMessageKind.Result);

            if (!string.IsNullOrWhiteSpace(s.Syntax))
            {
                ShellInterpreter.Instance.Output.WriteLine(ShellMessageKind.Result, MessageService.GetString("help-syntax") + ":");
                ShellInterpreter.Instance.Output.WriteLine(ShellMessageKind.Result, $"  {s.Syntax}");
                ShellInterpreter.Instance.Output.WriteLine(ShellMessageKind.Result);
            }

            if (!string.IsNullOrWhiteSpace(s.Example))
            {
                ShellInterpreter.Instance.Output.WriteLine(ShellMessageKind.Result, MessageService.GetString("help-example") + ":");
                var lines = s.Example.Split('\n');
                foreach (var l in lines)
                {
                    if (string.IsNullOrWhiteSpace(l))
                    {
                        continue;
                    }

                    ShellInterpreter.Instance.Output.WriteLine(ShellMessageKind.Result, $"  {l.Trim()}");
                }

                ShellInterpreter.Instance.Output.WriteLine(ShellMessageKind.Result);
            }

            return;
        }

        // Use consistent styling with command help
        if (!string.IsNullOrWhiteSpace(s.Description))
        {
            ShellInterpreter.Instance.Output.MarkupLine(ShellMessageKind.Result, $"{INDENT}{Theme.FormatHelpHeader(s.Description)}");
        }

        ShellInterpreter.Instance.Output.WriteLine(ShellMessageKind.Result);

        if (!string.IsNullOrWhiteSpace(s.Syntax))
        {
            WriteSectionHeader(MessageService.GetString("help-syntax"));

            // Apply syntax highlighting: keywords in cyan, placeholders in yellow, optional parts in dim
            var highlighted = s.Syntax;

            // Escape the syntax first
            highlighted = Markup.Escape(highlighted);

            // Build conditional open/close tags so monochrome (empty color slots)
            // does not produce invalid Spectre markup like "[]if[/]".
            static (string Open, string Close) Tags(string color) =>
                string.IsNullOrEmpty(color) ? (string.Empty, string.Empty) : ("[" + color + "]", "[/]");
            var (kwOpen, kwClose) = Tags(Theme.KeywordColorName);
            var (phOpen, phClose) = Tags(Theme.HelpPlaceholderColorName);
            var (varOpen, varClose) = Tags(Theme.HelpVariableColorName);

            // Highlight keywords (if, else, while, do, for, in, loop, break, continue, return, def)
            highlighted = System.Text.RegularExpressions.Regex.Replace(highlighted, @"\b(if|else|while|do|for|in|loop|break|continue|return|def)\b", kwOpen + "$1" + kwClose);

            // Highlight placeholders <...>
            highlighted = System.Text.RegularExpressions.Regex.Replace(highlighted, @"&lt;([^&]+)&gt;", phOpen + "<$1>" + phClose);

            // Highlight optional syntax [[[ ]]]
            highlighted = System.Text.RegularExpressions.Regex.Replace(highlighted, @"\[\[\[", "[dim][[[/]");
            highlighted = System.Text.RegularExpressions.Regex.Replace(highlighted, @"\]\]\]", "[dim]]][/]");

            // Highlight $ for variables
            highlighted = highlighted.Replace("$", varOpen + "$" + varClose);
            ShellInterpreter.Instance.Output.MarkupLine(ShellMessageKind.Result, $"{INDENT}{highlighted}");
            ShellInterpreter.Instance.Output.WriteLine(ShellMessageKind.Result);
        }

        if (!string.IsNullOrWhiteSpace(s.Example))
        {
            WriteSectionHeader(MessageService.GetString("help-example"));
            var parser = new StatementParser(s.Example);
            Statement? statement = null;
            try
            {
                statement = parser.ParseStatement();
#pragma warning disable CZ0001 // Empty Catch Clause
            }
            catch
            {
                // Ignore parse errors for highlighting purposes
            }
#pragma warning restore CZ0001 // Empty Catch Clause

            string highlighted;
            if (statement != null)
            {
                var highlighter = new HighlightingVisitor(s.Example, ShellInterpreter.Instance);
                statement.Accept(highlighter);
                var result = highlighter.GetResult();
                highlighted = result;
            }
            else
            {
                highlighted = Markup.Escape(s.Example);
            }

            var lines = highlighted.Split('\n');
            foreach (var l in lines)
            {
                if (string.IsNullOrWhiteSpace(l))
                {
                    continue;
                }

                var panel = new Panel(l)
                {
                    Border = BoxBorder.None,
                    Padding = new Padding(2, 0, 0, 0),
                };
                ShellInterpreter.Instance.Output.Render(ShellMessageKind.Result, panel);
            }

            ShellInterpreter.Instance.Output.WriteLine(ShellMessageKind.Result);
        }
    }

    private static void PrintStatementHelps()
    {
        var statements = EnumerateStatementHelp().ToList();
        if (statements.Count == 0)
        {
            return;
        }

        var stmtPanel = new Panel(Theme.FormatSectionHeader("Control Flow Statements"))
        {
            Border = BoxBorder.Rounded,
            BorderStyle = Theme.GetHelpBorderStyle(),
            Padding = new Padding(1, 0, 1, 0),
        };
        ShellInterpreter.Instance.Output.Render(ShellMessageKind.Result, stmtPanel);
        ShellInterpreter.Instance.Output.WriteLine(ShellMessageKind.Result);

        var table = new Table()
            .Border(TableBorder.None)
            .HideHeaders()
            .AddColumn(new TableColumn("Statement").Width(15))
            .AddColumn(new TableColumn("Description"));

        foreach (var s in statements.OrderBy(s => s.Name))
        {
            var desc = !string.IsNullOrWhiteSpace(s.Description)
                ? Theme.FormatHelpDescription(s.Description)
                : string.Empty;

            table.AddRow(INDENT + Theme.FormatKeyword(s.Name), desc);
        }

        ShellInterpreter.Instance.Output.Render(ShellMessageKind.Result, table);
        ShellInterpreter.Instance.Output.MarkupLine(ShellMessageKind.Result, string.Empty);
    }

    private static void PrintStatementHelps(bool plain)
    {
        var statements = EnumerateStatementHelp().ToList();
        if (statements.Count == 0)
        {
            return;
        }

        if (plain)
        {
            ShellInterpreter.Instance.Output.WriteLine(ShellMessageKind.Result, MessageService.GetString("help-control-flow-statements") + ":");
            ShellInterpreter.Instance.Output.WriteLine(ShellMessageKind.Result);
            foreach (var s in statements.OrderBy(s => s.Name))
            {
                ShellInterpreter.Instance.Output.WriteLine(ShellMessageKind.Result, $"  {s.Name}");
                if (!string.IsNullOrWhiteSpace(s.Description))
                {
                    ShellInterpreter.Instance.Output.WriteLine(ShellMessageKind.Result, $"    {s.Description}");
                }

                ShellInterpreter.Instance.Output.WriteLine(ShellMessageKind.Result);
            }
        }
        else
        {
            var stmtPanel = new Panel(Theme.FormatHelpHeader(MessageService.GetString("help-control-flow-statements")))
            {
                Border = BoxBorder.Rounded,
                BorderStyle = Theme.GetHelpBorderStyle(),
                Padding = new Padding(1, 0, 1, 0),
            };
            ShellInterpreter.Instance.Output.Render(ShellMessageKind.Result, stmtPanel);
            ShellInterpreter.Instance.Output.WriteLine(ShellMessageKind.Result);

            var table = new Table()
                .Border(TableBorder.None)
                .HideHeaders()
                .AddColumn(new TableColumn("Statement").Width(15))
                .AddColumn(new TableColumn("Description"));

            foreach (var s in statements.OrderBy(s => s.Name))
            {
                var desc = !string.IsNullOrWhiteSpace(s.Description)
                    ? Theme.FormatHelpDescription(s.Description)
                    : string.Empty;

                table.AddRow(INDENT + Theme.FormatKeyword(s.Name), desc);
            }

            ShellInterpreter.Instance.Output.Render(ShellMessageKind.Result, table);
            ShellInterpreter.Instance.Output.MarkupLine(ShellMessageKind.Result, string.Empty);
        }
    }

    private static IEnumerable<(string Name, string Key, string? Description, string? Syntax, string? Example)> EnumerateStatementHelp()
    {
        var stmtType = typeof(Statement);
        var asm = stmtType.Assembly;
        foreach (var t in asm.GetTypes())
        {
            if (!stmtType.IsAssignableFrom(t) || t.IsAbstract)
            {
                continue;
            }

            var helpAttr = t.GetCustomAttribute<AstHelpAttribute>();
            if (helpAttr == null)
            {
                continue;
            }

            var key = helpAttr.Key;
            var name = key.StartsWith("statement-", StringComparison.OrdinalIgnoreCase)
                ? key.Substring("statement-".Length)
                : key;

            string? GetStr(string suffix)
            {
                try
                {
                    return MessageService.GetString(key + suffix);
                }
                catch
                {
                    return null;
                }
            }

            var description = GetStr("-description");
            var syntax = GetStr("-syntax");
            var example = GetStr("-example");

            yield return (name, key, description, syntax, example);
        }
    }

    private static void WriteSectionHeader(string title)
    {
        var rule = new Rule(Theme.FormatHelpHeader(title))
        {
            Justification = Justify.Left,
            Style = Theme.GetMutedStyle(),
        };
        ShellInterpreter.Instance.Output.Render(ShellMessageKind.Result, rule);
    }

    private static string BuildPlainUsage(CommandFactory cmd)
    {
        var sb = new StringBuilder();
        foreach (var opt in cmd.Options)
        {
            var primary = opt.Name.FirstOrDefault();
            if (primary == null)
            {
                continue;
            }

            sb.Append("[-" + primary);
            if (!opt.PropertyInfo.PropertyType.IsAssignableFrom(typeof(bool)))
            {
                sb.Append(" <ARG>");
            }

            sb.Append("] ");
        }

        foreach (var p in cmd.Parameters)
        {
            var name = p.Name.FirstOrDefault();
            if (name == null)
            {
                continue;
            }

            sb.Append(p.IsRequired ? name + " " : "[" + name + "] ");
        }

        return sb.ToString().TrimEnd();
    }

    private static void PrintPlainCategory(string title, List<CommandFactory> commands)
    {
        if (commands.Count == 0)
        {
            return;
        }

        ShellInterpreter.Instance.Output.WriteLine(ShellMessageKind.Result, title + ":");
        foreach (var c in commands)
        {
            ShellInterpreter.Instance.Output.WriteLine(ShellMessageKind.Result, "  " + c.CommandName + " - " + (c.Description ?? string.Empty));
        }

        ShellInterpreter.Instance.Output.WriteLine(ShellMessageKind.Result);
    }

    private void RenderCommandList(CommandRunner app)
    {
        if (this.Plain)
        {
            ShellInterpreter.Instance.Output.WriteLine(ShellMessageKind.Result, MessageService.GetString("help-available-commands"));
            ShellInterpreter.Instance.Output.WriteLine(ShellMessageKind.Result);
        }
        else
        {
            // Create a nice header for the commands list
            var headerPanel = new Panel(Theme.FormatHelpHeader(MessageService.GetString("help-available-commands")))
            {
                Border = BoxBorder.Rounded,
                BorderStyle = Theme.GetHelpBorderStyle(),
                Padding = new Padding(1, 0, 1, 0),
            };
            ShellInterpreter.Instance.Output.Render(ShellMessageKind.Result, headerPanel);
            ShellInterpreter.Instance.Output.WriteLine(ShellMessageKind.Result);
        }

        // Group commands by category (basic heuristic based on name patterns)
        var connectionCmds = new List<CommandFactory>();
        var dataCmds = new List<CommandFactory>();
        var managementCmds = new List<CommandFactory>();
        var utilityCmds = new List<CommandFactory>();

        foreach (var cmd in EnumeratePrimaryCommands(app))
        {
            if (this.Details)
            {
                HelpCommand.PrintCommandHelp(cmd.CommandName, app, this.Plain);
                continue;
            }

            // Categorize commands
            if (cmd.CommandName.Contains("connect") || cmd.CommandName == "disconnect")
            {
                connectionCmds.Add(cmd);
            }
            else if (cmd.CommandName == "query" || cmd.CommandName == "print" || cmd.CommandName.Contains("item") || cmd.CommandName == "rm")
            {
                dataCmds.Add(cmd);
            }
            else if (cmd.CommandName.StartsWith("mk") || cmd.CommandName.StartsWith("rm") || cmd.CommandName == "create" || cmd.CommandName == "delete")
            {
                managementCmds.Add(cmd);
            }
            else
            {
                utilityCmds.Add(cmd);
            }
        }

        if (!this.Details)
        {
            if (this.Plain)
            {
                // Plain category listing
                PrintPlainCategory(MessageService.GetString("help-category-connection"), connectionCmds);
                PrintPlainCategory(MessageService.GetString("help-category-data-operations"), dataCmds);
                PrintPlainCategory(MessageService.GetString("help-category-management"), managementCmds);
                PrintPlainCategory(MessageService.GetString("help-category-utilities"), utilityCmds);
            }
            else
            {
                PrintCommandCategory(MessageService.GetString("help-category-connection-styled"), connectionCmds);
                PrintCommandCategory(MessageService.GetString("help-category-data-operations-styled"), dataCmds);
                PrintCommandCategory(MessageService.GetString("help-category-management-styled"), managementCmds);
                PrintCommandCategory(MessageService.GetString("help-category-utilities-styled"), utilityCmds);
            }
        }

        PrintStatementHelps(this.Plain);
        PrintHelpTopics(this.Plain);
    }
}