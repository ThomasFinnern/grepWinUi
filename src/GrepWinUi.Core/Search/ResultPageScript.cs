using System.Globalization;
using System.Text.Json;

namespace GrepWinUi.Core.Search;

/// <summary>
/// Clicks between the two result panes: the file list page reports a click on a file row to the program
/// (WebView2 <c>postMessage</c>), the program scrolls the matching lines pane to that file; a double click
/// opens the file view.
/// </summary>
public static class ResultPageScript
{
    /// <summary>Message kind of a click on a file row.</summary>
    public const string ClickKind = "click";

    /// <summary>Message kind of a double click on a file row.</summary>
    public const string OpenKind = "open";

    /// <summary>Message kind of the button "Show all" (matching lines page).</summary>
    public const string ShowAllKind = "showAll";

    /// <summary>Script of a cut matching lines page: its button "Show all" posts <c>{"kind":"showAll"}</c>.</summary>
    public const string ShowAll = """
        document.getElementById('showAll').addEventListener('click', function () {
            this.disabled = true;
            if (window.chrome && window.chrome.webview) { window.chrome.webview.postMessage({ kind: 'showAll' }); }
        });
        """;

    /// <summary>True for the message of the button "Show all".</summary>
    public static bool IsShowAll(string json) => Parse(json, ShowAllKind, _ => true);

    /// <summary>
    /// Script of the file list page: a click on a row with <c>data-file</c> marks that row (CSS class
    /// <c>highlight</c>, as in the old program; any other row loses it) and posts
    /// <c>{"kind":"click","file":index}</c> to the program; a double click posts the kind <c>open</c>
    /// (and removes the text selection the browser makes). A right click marks the row like a click and keeps its
    /// index in <c>menuFile</c> (null beside the rows) for the menu, see <see cref="GetMenuFile"/>.
    /// </summary>
    public const string FileList = """
        function post(kind, row) {
            if (window.chrome && window.chrome.webview) {
                window.chrome.webview.postMessage({ kind: kind, file: Number(row.dataset.file) });
            }
        }
        var menuFile = null;
        function select(row) {
            document.querySelectorAll('tr.highlight').forEach(function (other) { other.classList.remove('highlight'); });
            row.classList.add('highlight');
            post('click', row);
        }
        document.addEventListener('click', function (event) {
            var row = event.target.closest('tr[data-file]');
            if (row) { select(row); }
        });
        document.addEventListener('contextmenu', function (event) {
            var row = event.target.closest('tr[data-file]');
            menuFile = row ? Number(row.dataset.file) : null;
            if (row) { select(row); }
        });
        document.addEventListener('dblclick', function (event) {
            var row = event.target.closest('tr[data-file]');
            if (!row) { return; }
            window.getSelection().removeAllRanges();
            post('open', row);
        });
        """;

    /// <summary>Script that returns the file index of the last right click (null beside the rows or on a page without files).</summary>
    public const string GetMenuFile = "typeof menuFile === 'number' ? menuFile : null";

    /// <summary>File index from the result of <see cref="GetMenuFile"/>; null when no file was clicked.</summary>
    public static int? ParseMenuFile(string json) =>
        int.TryParse(json, NumberStyles.None, CultureInfo.InvariantCulture, out int index) ? index : null;

    /// <summary>Id of the element where the lines of file number <paramref name="index"/> start in the matching lines page.</summary>
    public static string FileId(int index) => $"file-{index}";

    /// <summary>Script for the matching lines pane: scrolls the start of file <paramref name="index"/> to the top (nothing if it isn't there).</summary>
    public static string ScrollToFile(int index) =>
        $"(function () {{ var e = document.getElementById('{FileId(index)}'); if (e) {{ e.scrollIntoView({{ block: 'start' }}); }} }})();";

    /// <summary>
    /// File index of a click message from the file list page (<c>WebMessageAsJson</c>), null for any other
    /// or broken message and for a negative index.
    /// </summary>
    public static int? ParseFileClick(string json) => ParseFile(json, ClickKind);

    /// <summary>File index of a double click message, null for any other message (see <see cref="ParseFileClick"/>).</summary>
    public static int? ParseFileOpen(string json) => ParseFile(json, OpenKind);

    private static int? ParseFile(string json, string wantedKind) => Parse<int?>(json, wantedKind, root =>
        root.TryGetProperty("file", out JsonElement file) && file.ValueKind == JsonValueKind.Number
            && file.TryGetInt32(out int index) && index >= 0
            ? index
            : null);

    /// <summary>Reads a message of the wanted kind; default for any other or broken message.</summary>
    private static T? Parse<T>(string json, string wantedKind, Func<JsonElement, T> read)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(json);
            JsonElement root = document.RootElement;
            return root.ValueKind == JsonValueKind.Object
                && root.TryGetProperty("kind", out JsonElement kind) && kind.ValueKind == JsonValueKind.String
                && kind.GetString() == wantedKind
                ? read(root)
                : default;
        }
        catch (JsonException)
        {
            return default;
        }
    }
}
