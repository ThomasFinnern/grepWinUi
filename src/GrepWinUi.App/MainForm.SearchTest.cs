using GrepWinUi.App.Results;
using GrepWinUi.App.Search;
using GrepWinUi.Core.AppData.Search;
using GrepWinUi.Core.AppData.Session;
using GrepWinUi.Core.Search;

namespace GrepWinUi.App;

/// <summary>Tools → Test search string.</summary>
public sealed partial class MainForm
{
    private SearchTestForm? _searchTest;

    /// <summary>Opens the test window (<see cref="SearchTest.Start"/>), or brings the open one to the front.</summary>
    private void TestSearchString()
    {
        if (_searchTest is null || _searchTest.IsDisposed)
        {
            (SearchQuery query, string sample) = SearchTest.Start(
                (ActiveMdiChild as ResultForm)?.Query ?? new SearchQuery(), _store.Load<SearchTestData>().Value.SampleText);
            SearchTestForm form = new(query, sample, ShowRegexInfo, UseForSearch);
            form.FormClosing += (_, _) => SaveSampleText(form.SampleText);
            _searchTest = form;
            form.Show(this);
        }
        _searchTest.Activate();
    }

    /// <summary>"Use for search": search properties of the active window (without one: a new window) with the tested search string.</summary>
    private void UseForSearch(SearchQuery tested)
    {
        ResultForm form = ActiveMdiChild as ResultForm ?? CreateResultForm(_lists.StartQuery(Config));
        Activate();
        ShowSearchProperties(form, SearchTest.CopySearchString(tested, form.Query.Copy()));
    }

    /// <summary>Saves <c>SearchTest.json</c> (problems are ignored: only the sample is lost).</summary>
    private void SaveSampleText(string text)
    {
        if (text.Length > SearchTestData.MaxLength)
        {
            return;
        }
        try
        {
            _store.Save(new SearchTestData { SampleText = text });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Only the sample text of the next test is lost.
        }
    }
}
