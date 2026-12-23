using CommandLine;
using GrepWinUi.App.Options;
using GrepWinUi.Core;
using GrepWinUi.Core.AppData.CommandLine;
using GrepWinUi.Core.AppData.Config;
using GrepWinUi.Core.AppData.Search;
using GrepWinUi.Core.AppData.Session;
using SaveAndLoad;

namespace GrepWinUi.App;

/// <summary>Application entry point.</summary>
internal static class Program
{
    /// <summary>
    /// Reads the command line (/? shows the help and ends; errors are shown and the command line is not used),
    /// loads the user settings and starts the main window.
    /// </summary>
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();

        CommandLineResult<AppCommandLine> commandLine = CommandLineMapping.WithFolderWords(
            CommandLineParser.Parse<AppCommandLine>(args), Environment.CurrentDirectory);
        if (commandLine.HelpRequested)
        {
            using TextInfoForm help = new($"{AppInfo.ProductName} command line", CommandLineHelp.Text<AppCommandLine>());
            help.ShowDialog();
            return;
        }
        if (commandLine.Errors.Count > 0)
        {
            MessageBox.Show(string.Join("\n", commandLine.Errors) + "\n\nThe command line is not used. /? shows the help.",
                $"{AppInfo.ProductName} command line", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        ObjectStore store = new(StorageFolders.ForProduct(AppInfo.ProductName));
        LoadResult<AppConfig> config = store.Load<AppConfig>();
        if (config.Problem is not null)
        {
            MessageBox.Show(config.Problem, AppInfo.ProductName, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        SearchLists lists = SearchLists.Load(store, out IReadOnlyList<string> listProblems);
        lists.ApplySettings(config.Value);
        if (listProblems.Count > 0)
        {
            MessageBox.Show(string.Join("\n\n", listProblems), AppInfo.ProductName, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        LastUsedFiles lastUsed = store.Load<LastUsedFiles>().Value;
        RecentFilesList recentFiles = store.Load<RecentFilesList>().Value;
        recentFiles.TrimToMaxCount();

        Application.Run(new MainForm(config.Value, lists, lastUsed, recentFiles, store,
            commandLine.Errors.Count == 0 ? commandLine : null));
    }
}
