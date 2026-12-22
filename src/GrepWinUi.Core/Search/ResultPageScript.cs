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

    /// <summary>Selects everything on the page (Search → Select all).</summary>
    public const string SelectAll = "window.getSelection().selectAllChildren(document.body);";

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
        function mark(row) {
            document.querySelectorAll('tr.highlight').forEach(function (other) { other.classList.remove('highlight'); });
            row.classList.add('highlight');
        }
        function select(row) {
            mark(row);
            post('click', row);
        }
        function showFile(index) {
            var row = document.querySelector('tr[data-file="' + index + '"]');
            if (row) { mark(row); row.scrollIntoView({ block: 'nearest' }); }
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
    /// Script function <c>scrollToMatch(element)</c>: element to the middle of the window; sideways back to the start of the
    /// line (line number visible) when it fits there, else to the middle too.
    /// </summary>
    public const string ScrollToMatch = """
        function scrollToMatch(match) {
            match.scrollIntoView({ block: 'center', inline: 'nearest' });
            var box = match.getBoundingClientRect();
            var left = box.left + window.scrollX;
            var width = document.documentElement.clientWidth;
            var fits = left + Math.min(box.width, width / 2) < width;
            window.scrollTo(fits ? 0 : left - width / 2, window.scrollY);
        }
        """;

    /// <summary>Script for the file list pane: marks the row of file <paramref name="index"/> and scrolls it into view (no message).</summary>
    public static string ShowFile(int index) => $"if (window.showFile) {{ showFile({index}); }}";

    /// <summary>
    /// Script for the matching lines pane: gives element number <paramref name="index"/> (hit, or matching line with
    /// <paramref name="lines"/>) the class <c>Current</c> and scrolls to it; -1 only removes the mark.
    /// </summary>
    public static string ShowMatch(int index, bool lines) => $$"""
        (function () {
            {{ScrollToMatch}}
            if (window.currentMatch) { window.currentMatch.classList.remove('Current'); }
            var all = {{(lines ? "document.querySelectorAll('.Line:not(.ContextLine)')" : "document.getElementsByClassName('Token')")}};
            var match = window.currentMatch = all[{{index}}] || null;
            if (match) {
                match.classList.add('Current');
                scrollToMatch(match);
            }
        })();
        """;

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
