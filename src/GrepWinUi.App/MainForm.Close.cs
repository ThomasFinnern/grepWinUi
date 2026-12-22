using GrepWinUi.App.Results;
using GrepWinUi.Core;

namespace GrepWinUi.App;

/// <summary>File → Close search view / Close All searches / Close All but this search.</summary>
public sealed partial class MainForm
{
    /// <summary>
    /// Closes result forms (each with its file view); one that asks about its running replace may stay open.
    /// The file view is a window of its own, not an MDI child: Ctrl+W there closes only the file view.
    /// </summary>
    private void CloseSearches(CloseScope scope)
    {
        foreach (ResultForm form in CloseChoice.Of(MdiChildren.OfType<ResultForm>(), ActiveMdiChild as ResultForm, scope))
        {
            form.Close();
        }
    }

    private void UpdateCloseItems()
    {
        int searches = MdiChildren.OfType<ResultForm>().Count(form => !form.IsDisposed);
        _closeItem.Enabled = searches > 0;
        _closeAllItem.Enabled = searches > 0;
        _closeOthersItem.Enabled = searches > 1;
    }
}
