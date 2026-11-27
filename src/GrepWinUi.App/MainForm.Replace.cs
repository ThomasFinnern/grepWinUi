using GrepWinUi.App.Results;
using GrepWinUi.App.Search;
using GrepWinUi.Core.Replace;
using GrepWinUi.Core.Search;

namespace GrepWinUi.App;

/// <summary>Main window: Search → Replace.</summary>
public sealed partial class MainForm
{
    /// <summary>Search → Replace (menu handler): see <see cref="ReplaceAsync"/>.</summary>
    private void Replace() => _ = ReplaceAsync();

    /// <summary>
    /// Search → Replace (only when the active result form has a result with files and nothing runs):
    /// the replace dialog; Exit / Replace keep the replace values in the form's query and the lists.
    /// Replace: one confirmation (default No), then the replace in the background
    /// (<see cref="ResultForm.RunReplaceAsync"/>; "Confirm each file" asks Yes / No / Cancel per file) and a
    /// report at the end. The shown result is not searched again.
    /// </summary>
    private async Task ReplaceAsync()
    {
        if (ActiveMdiChild is not ResultForm { Result: SearchResult result, IsSearching: false, IsReplacing: false } form
            || result.Files.Count == 0)
        {
            return;
        }
        if (Replacer.CannotReplaceReason(result.Query) is string reason)
        {
            MessageBox.Show(this, reason, "Replace", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using ReplacePropertiesForm dialog = new(form.Query, result.Query.SearchString, _lists);
        if (dialog.ShowDialog(form) != DialogResult.OK)
        {
            return;
        }
        form.ApplySearch(dialog.Query, form.ViewOptions);
        _lists.RememberReplace(dialog.Query);
        try
        {
            _lists.Save(_store);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, ex.Message, "Search lists not saved", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        if (!dialog.ReplaceRequested)
        {
            return;
        }

        if (MessageBox.Show(form, ReplaceText.Confirmation(dialog.Query, result), "Replace",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
        {
            return;
        }

        ReplaceReport? report;
        try
        {
            report = await form.RunReplaceAsync(dialog.Query, file => AskFile(form, file));
        }
        catch (Exception ex)
        {
            // Unexpected error in the background replace: show it instead of losing it.
            MessageBox.Show(this, ex.Message, "Replace failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }
        if (report is not null && !IsDisposed)
        {
            MessageBox.Show(this, ReplaceText.Report(report, result.Files.Count), "Replace",
                MessageBoxButtons.OK, report.Problems.Any() ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
        }
    }

    /// <summary>
    /// "Confirm each file": asks on the UI thread (called from the background replace).
    /// A closed window answers Cancel.
    /// </summary>
    private static ReplaceAnswer AskFile(ResultForm form, FileResult file)
    {
        try
        {
            return form.Invoke(() => MessageBox.Show(form, ReplaceText.FileQuestion(file), "Confirm each file",
                MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question) switch
            {
                DialogResult.Yes => ReplaceAnswer.Yes,
                DialogResult.No => ReplaceAnswer.No,
                _ => ReplaceAnswer.Cancel,
            });
        }
        catch (Exception ex) when (ex is ObjectDisposedException or InvalidOperationException)
        {
            return ReplaceAnswer.Cancel;
        }
    }
}
