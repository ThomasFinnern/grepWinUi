using GrepWinUi.App.Results;
using GrepWinUi.Core.AppData.Config;
using GrepWinUi.Core.Search;
using Microsoft.Web.WebView2.Core;

namespace GrepWinUi.App;

/// <summary>File → Save search result as ... (text, file list HTML, matching lines HTML, PDF).</summary>
public sealed partial class MainForm
{
    /// <summary>
    /// Asks for the file and saves the active window's result there in the background, with its view options. The status bar
    /// shows the path or the problem (also a message box). Never throws.
    /// </summary>
    private async Task ExportResultAsync(ResultExportKind kind)
    {
        if (ActiveMdiChild is not ResultForm { Result: SearchResult result } form)
        {
            return;
        }
        using SaveFileDialog dialog = new()
        {
            Title = "Save search result as",
            Filter = ResultExport.DialogFilter(kind),
            DefaultExt = ResultExport.Extension(kind),
            InitialDirectory = FileDialogFolder(),
            FileName = ResultExport.SuggestedName(kind, result.Query.SearchString),
        };
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        string path = dialog.FileName;
        if (await SaveExportAsync(form, result, kind, path) is string problem && !IsDisposed)
        {
            MessageBox.Show(this, $"{path}\n\n{problem}", "Search result not saved", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    /// <summary>
    /// Saves <paramref name="result"/> with the view options of <paramref name="form"/> (menu and command line). The status
    /// bar shows the path or the problem. Returns the problem, null when saved; never throws.
    /// </summary>
    private async Task<string?> SaveExportAsync(ResultForm form, SearchResult result, ResultExportKind kind, string path)
    {
        ResultViewOptions view = form.ViewOptions with { };
        form.ShowSaveStatus((status, text) => status.Saving(text), path);
        try
        {
            await ResultExport.WriteFileAsync(path, file => WriteExportAsync(kind, file, result, view));
            form.ShowSaveStatus((status, text) => status.Saved(text), path);
            _lastUsed.RememberExportFile(path, isHtml: kind is ResultExportKind.FileListHtml or ResultExportKind.MatchingLinesHtml);
            SaveLastUsed();
            return null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException
            or WebView2RuntimeNotFoundException or System.Runtime.InteropServices.COMException)
        {
            form.ShowSaveStatus((status, text) => status.NotSaved(text), ex.Message);
            return ex.Message;
        }
    }

    private Task WriteExportAsync(ResultExportKind kind, string file, SearchResult result, ResultViewOptions view)
    {
        string background = ResultForm.Background;
        string Css(string name) => ResultCss.Load(_store.Folders, name).Text;
        switch (kind)
        {
            case ResultExportKind.Text:
                return Task.Run(() =>
                {
                    using StreamWriter writer = new(file, append: false, ResultExport.Encoding);
                    ResultExport.WriteText(writer, result, view);
                });
            case ResultExportKind.FileListHtml:
                return Task.Run(() => File.WriteAllText(file,
                    ResultPageHtml.FileList(result, Css(ResultCss.FileListFileName), background, withScript: false), ResultExport.Encoding));
            case ResultExportKind.MatchingLinesHtml:
                return Task.Run(() => File.WriteAllText(file,
                    ResultPageHtml.MatchingLines(result, view, Css(ResultCss.MatchingLinesFileName), background, allLines: true), ResultExport.Encoding));
            default:
                return WritePdfAsync(file, result, view);
        }
    }

    /// <summary>The print page as PDF, made by a WebView2 that is never shown.</summary>
    private async Task WritePdfAsync(string file, SearchResult result, ResultViewOptions view)
    {
        string html = await Task.Run(() => ResultPrintHtml.Page(result, view, DateTime.Now));
        CoreWebView2Environment environment = await WebViewEnvironment();
        CoreWebView2Controller controller = await environment.CreateCoreWebView2ControllerAsync(Handle);
        using PageLoader loader = new("Pdf");
        try
        {
            controller.IsVisible = false;
            CoreWebView2 page = controller.CoreWebView2;
            TaskCompletionSource<bool> loaded = new();
            page.NavigationCompleted += (_, e) => loaded.TrySetResult(e.IsSuccess);
            if (loader.Show(page, html) is string problem)
            {
                throw new IOException(problem);
            }
            CoreWebView2PrintSettings settings = environment.CreatePrintSettings();
            if (System.Globalization.RegionInfo.CurrentRegion.IsMetric)
            {
                // A4 in inches; the standard is US Letter.
                (settings.PageWidth, settings.PageHeight) = (8.27, 11.69);
            }
            if (!await loaded.Task || !await page.PrintToPdfAsync(file, settings))
            {
                throw new IOException("The PDF file could not be created.");
            }
        }
        finally
        {
            controller.Close();
        }
    }
}
