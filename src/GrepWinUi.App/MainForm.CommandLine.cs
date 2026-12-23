using CommandLine;
using GrepWinUi.App.Results;
using GrepWinUi.Core.AppData.CommandLine;
using GrepWinUi.Core.AppData.Config;
using GrepWinUi.Core.AppData.Search;
using GrepWinUi.Core.Replace;
using GrepWinUi.Core.Search;

namespace GrepWinUi.App;

/// <summary>Main window: runs the program's command line (<see cref="AppCommandLine"/>) at start.</summary>
public sealed partial class MainForm
{
    /// <summary>True when /CloseAfterCommandsDone closes the program (the windows are then not saved for reopening).</summary>
    private bool _closedByCommandLine;

    /// <summary>State while a command line runs: what the options set so far (<see cref="CommandLineTarget"/>) and the form of the last Search.</summary>
    private sealed class CommandLineRun(CommandLineTarget target)
    {
        public CommandLineTarget Target { get; } = target;

        public SearchQuery Query => Target.Query;

        public ResultViewOptions View => Target.View;

        public ResultForm? LastSearch { get; set; }

        /// <summary>Options of the line whose commands are running.</summary>
        public AppCommandLine Items { get; set; } = new();

        /// <summary>True after OpenQuery until a Search or SaveQuery uses the query.</summary>
        public bool HasUnusedQuery { get; set; }
    }

    /// <summary>Does one command: the run state, the command's value (a full path for file values, else null), the command file depth.</summary>
    private delegate Task<bool> CommandHandler(CommandLineRun run, string? value, int depth);

    /// <summary>
    /// Command table: command name (<see cref="AppCommandLine"/>) → what it does. A new command = a [Command] in
    /// <see cref="AppCommandLine"/> + one line here + its method. A command without a line is reported when it is used.
    /// </summary>
    private Dictionary<string, CommandHandler> CommandTable() => new(StringComparer.OrdinalIgnoreCase)
    {
        [AppCommandLine.OpenQueryCommand] = (run, value, depth) => Task.FromResult(OpenQueryCommand(run, value!)),
        [AppCommandLine.SaveQueryCommand] = (run, value, depth) => Task.FromResult(SaveQueryCommand(run, value!)),
        [AppCommandLine.SearchCommand] = (run, value, depth) => SearchCommandAsync(run),
        [AppCommandLine.ReplaceCommand] = (run, value, depth) => ReplaceCommandAsync(run),
        [AppCommandLine.SaveResultCommand] = (run, value, depth) => Task.FromResult(SaveResultCommand(run, value!)),
        [AppCommandLine.SaveTextCommand] = (run, value, depth) => ExportCommandAsync(run, AppCommandLine.SaveTextCommand, ResultExportKind.Text, value!),
        [AppCommandLine.SaveHtmlCommand] = (run, value, depth) => ExportCommandAsync(run, AppCommandLine.SaveHtmlCommand, ResultExportKind.MatchingLinesHtml, value!),
        [AppCommandLine.SaveFileListHtmlCommand] = (run, value, depth) => ExportCommandAsync(run, AppCommandLine.SaveFileListHtmlCommand, ResultExportKind.FileListHtml, value!),
        [AppCommandLine.SavePdfCommand] = (run, value, depth) => ExportCommandAsync(run, AppCommandLine.SavePdfCommand, ResultExportKind.Pdf, value!),
        [AppCommandLine.CmdFileCommand] = (run, value, depth) => CommandFileAsync(run, value!, depth),
    };

    /// <summary>Options → Command line search parameters: all options with their parameter and all commands.</summary>
    private void ShowCommandLineParameters()
    {
        using Options.CommandLineInfoForm info = Options.CommandLineInfoForm.For<AppCommandLine>("Command line search parameters");
        info.ShowDialog(this);
    }

    /// <summary>Start values of a command line run: the standard query and a copy of the view settings.</summary>
    private CommandLineTarget NewCommandLineTarget() => new(SearchQuery.CreateDefault(Config), Config.ResultView with { });

    /// <summary>
    /// Runs the command line: its options and commands (<see cref="RunLineAsync"/>, starting with the default query);
    /// options without any command, or an OpenQuery whose query was not used, open a new result form with that query and its
    /// search properties dialog;
    /// then the file words are opened (result or query files). /CloseAfterCommandsDone ends the program at the end.
    /// A problem is shown and stops the remaining commands.
    /// </summary>
    private async Task RunCommandLineAsync(CommandLineResult<AppCommandLine> commandLine)
    {
        CommandLineRun run = new(NewCommandLineTarget());
        string currentFolder = Environment.CurrentDirectory;
        bool ok = await RunLineAsync(commandLine.Options, commandLine.Commands, run, currentFolder, depth: 0);
        if (ok && !IsDisposed && ((run.HasUnusedQuery && !run.Target.CloseAtEnd)
            || (commandLine.Commands.Count == 0 && CommandLineMapping.HasSearchOptions(commandLine.Options))))
        {
            ShowSearchProperties(CreateResultForm(run.Query.Copy(), run.View));
        }
        if (ok)
        {
            OpenCommandLineFiles(commandLine.Files, currentFolder);
        }
        if (run.Target.CloseAtEnd && !IsDisposed)
        {
            _closedByCommandLine = true;
            Close();
        }
    }

    /// <summary>
    /// One command line: first all its options (option table <see cref="CommandLineMapping.OptionTable"/>) onto
    /// <paramref name="run"/>, then its commands in order (command table <see cref="CommandTable"/>). Search waits until the search is done. Relative file names are taken from <paramref name="baseFolder"/>.
    /// False when a command could not be done (message shown) or the user stopped a replace.
    /// </summary>
    private async Task<bool> RunLineAsync(
        AppCommandLine items, IReadOnlyList<CommandCall> commands, CommandLineRun run, string baseFolder, int depth)
    {
        CommandLineMapping.ApplyTo(items, run.Target);
        Dictionary<string, CommandHandler> table = CommandTable();
        foreach (CommandCall command in commands)
        {
            // Set for each command: a CmdFile before it has run other lines.
            run.Items = items;
            string? value = command.Value is null ? null : CommandLineMapping.FullPath(command.Value, baseFolder);
            bool done = table.TryGetValue(command.Name, out CommandHandler? handler)
                ? await handler(run, value, depth)
                : CommandProblem($"No handler for command '{command.Name}'.");
            if (!done || IsDisposed)
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>OpenQuery=file: the query of the file is used from now on (also on top of Last used search files).</summary>
    private bool OpenQueryCommand(CommandLineRun run, string path)
    {
        string file = File.Exists(path) ? path : SearchQueryFile.WithExtension(path);
        try
        {
            run.Target.OpenQuery(SearchQueryFile.Load(file), run.Items);
            run.HasUnusedQuery = true;
            RememberQueryFile(file);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            return CommandProblem($"OpenQuery: '{file}' not opened: {ex.Message}");
        }
    }

    /// <summary>SaveQuery=file: the query so far as query file (also on top of Last used search files); needs no Search.</summary>
    private bool SaveQueryCommand(CommandLineRun run, string path)
    {
        string file = SearchQueryFile.WithExtension(path);
        try
        {
            SearchQueryFile.Save(run.Query, file);
            run.HasUnusedQuery = false;
            RememberQueryFile(file);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return CommandProblem($"SaveQuery: '{file}' not saved: {ex.Message}");
        }
    }

    /// <summary>Search: a new result form with the query so far; waits until the search is done.</summary>
    private async Task<bool> SearchCommandAsync(CommandLineRun run)
    {
        ResultForm form = CreateResultForm(run.Query.Copy(), run.View);
        run.LastSearch = form;
        run.HasUnusedQuery = false;
        await form.RunSearchAsync(Config.ShowFileNamesWhileSearching);
        return true;
    }

    /// <summary>Replace: in the result of the last Search, with the replace options so far; asks once (as the menu).</summary>
    private async Task<bool> ReplaceCommandAsync(CommandLineRun run)
    {
        if (run.LastSearch is not { IsDisposed: false, Result: SearchResult result } form || result.Files.Count == 0)
        {
            return CommandProblem("Replace: there is no result with files of a Search before it.");
        }
        if (Replacer.CannotReplaceReason(result.Query) is string reason)
        {
            return CommandProblem($"Replace: {reason}");
        }
        form.Activate();
        return await ConfirmAndReplaceAsync(form, result, run.Query);
    }

    /// <summary>SaveResult=file: the result of the last Search as result file (also on top of Last used search files).</summary>
    private bool SaveResultCommand(CommandLineRun run, string path)
    {
        if (run.LastSearch?.Result is not SearchResult result)
        {
            return CommandProblem("SaveResult: there is no result of a Search before it.");
        }
        string file = SearchResultFile.WithExtension(path);
        try
        {
            SearchResultFile.Save(result, file);
            RememberResultFile(file);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return CommandProblem($"SaveResult: '{file}' not saved: {ex.Message}");
        }
    }

    /// <summary>SaveText / SaveHtml / SaveFileListHtml / SavePdf=file: as File → Save search result as ..., without a dialog.</summary>
    private async Task<bool> ExportCommandAsync(CommandLineRun run, string command, ResultExportKind kind, string path)
    {
        if (run.LastSearch is not { Result: SearchResult result } form)
        {
            return CommandProblem($"{command}: there is no result of a Search before it.");
        }
        string file = ResultExport.WithExtension(kind, path);
        return await SaveExportAsync(form, result, kind, file) is not string problem
            || CommandProblem($"{command}: '{file}' not saved: {problem}");
    }

    /// <summary>
    /// CmdFile=file: reads the file, checks all its lines first (errors: shown, nothing of the file runs), then runs
    /// each line (its options, commands, then its file words) with the same query. Relative names in the file are
    /// taken from the file's folder. At most <see cref="CommandLineMapping.MaxCommandFileDepth"/> nested files.
    /// </summary>
    private async Task<bool> CommandFileAsync(CommandLineRun run, string path, int depth)
    {
        if (depth >= CommandLineMapping.MaxCommandFileDepth)
        {
            return CommandProblem($"CmdFile: more than {CommandLineMapping.MaxCommandFileDepth} nested command files ('{path}').");
        }
        string text;
        try
        {
            text = File.ReadAllText(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return CommandProblem($"CmdFile: '{path}' not readable: {ex.Message}");
        }

        string folder = Path.GetDirectoryName(path) ?? Environment.CurrentDirectory;
        List<CommandLineResult<AppCommandLine>> lines =
            [.. CommandFile.Lines(text).Select(words => CommandLineMapping.WithFolderWords(CommandLineParser.Parse<AppCommandLine>(words), folder))];
        List<string> errors = [.. lines.SelectMany((line, index) => line.Errors.Select(error => $"Line {index + 1}: {error}"))];
        if (errors.Count > 0)
        {
            return CommandProblem($"CmdFile '{path}' is not run:\n" + string.Join("\n", errors));
        }

        foreach (CommandLineResult<AppCommandLine> line in lines)
        {
            if (!await RunLineAsync(line.Options, line.Commands, run, folder, depth + 1))
            {
                return false;
            }
            OpenCommandLineFiles(line.Files, folder);
        }
        return true;
    }

    /// <summary>Opens the file words of a command line (result or query files); a missing file is reported.</summary>
    private void OpenCommandLineFiles(IReadOnlyList<string> files, string baseFolder)
    {
        foreach (string word in files)
        {
            string path = CommandLineMapping.FullPath(word, baseFolder);
            if (File.Exists(path))
            {
                OpenSearchFile(path);
            }
            else
            {
                CommandProblem($"File not found: '{path}'");
            }
        }
    }

    /// <summary>Shows a problem of the command line; always false (the command was not done).</summary>
    private bool CommandProblem(string text)
    {
        if (!IsDisposed)
        {
            MessageBox.Show(this, text, "Command line", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        return false;
    }
}
