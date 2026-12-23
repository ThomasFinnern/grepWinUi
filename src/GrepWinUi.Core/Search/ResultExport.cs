using System.Text;
using GrepWinUi.Core.AppData.Config;

namespace GrepWinUi.Core.Search;

/// <summary>Kinds of File → Save search result as ...</summary>
public enum ResultExportKind
{
    /// <summary>Text file: summary, file paths and lines.</summary>
    Text,

    /// <summary>Page of the file list.</summary>
    FileListHtml,

    /// <summary>Page of the matching lines, all of them.</summary>
    MatchingLinesHtml,

    /// <summary>The print page (<see cref="ResultPrintHtml"/>) as PDF.</summary>
    Pdf,
}

/// <summary>Contents and file names of a search result saved for other programs (can't be opened again as a result).</summary>
public static class ResultExport
{
    private const int MaxNameLength = 40;

    /// <summary>File name extension, e.g. ".txt".</summary>
    public static string Extension(ResultExportKind kind) => kind switch
    {
        ResultExportKind.Text => ".txt",
        ResultExportKind.Pdf => ".pdf",
        _ => ".html",
    };

    /// <summary>The path with <see cref="Extension"/> added when it has no extension ("todo" → "todo.txt").</summary>
    public static string WithExtension(ResultExportKind kind, string path) =>
        Path.HasExtension(path) ? path : path + Extension(kind);

    /// <summary>Filter of the save dialog.</summary>
    public static string DialogFilter(ResultExportKind kind) => kind switch
    {
        ResultExportKind.Text => "Text files (*.txt)|*.txt|All files (*.*)|*.*",
        ResultExportKind.Pdf => "PDF files (*.pdf)|*.pdf|All files (*.*)|*.*",
        _ => "HTML files (*.html;*.htm)|*.html;*.htm|All files (*.*)|*.*",
    };

    /// <summary>
    /// Suggested file name from the search string, e.g. "foo_lines.html"; characters not allowed in file names become
    /// "_", long ones are cut, "SearchResult" when nothing is left.
    /// </summary>
    public static string SuggestedName(ResultExportKind kind, string searchString)
    {
        char[] invalid = Path.GetInvalidFileNameChars();
        string name = string.Concat(searchString.Select(character => invalid.Contains(character) ? '_' : character));
        name = (name.Length > MaxNameLength ? name[..MaxNameLength] : name).Trim(' ', '.', '_');
        string part = kind switch
        {
            ResultExportKind.FileListHtml => "_files",
            ResultExportKind.MatchingLinesHtml => "_lines",
            _ => "",
        };
        return (name.Length == 0 ? "SearchResult" : name) + part + Extension(kind);
    }

    /// <summary>
    /// Writes the text file: title, summary and problems, then per file its path and all its lines, as the view options
    /// show them. A line before / after a match has "-" instead of ":" behind its number; "--" parts groups of lines
    /// that don't follow each other.
    /// </summary>
    public static void WriteText(TextWriter writer, SearchResult result, ResultViewOptions view)
    {
        writer.WriteLine($"{ResultPageHtml.LinesTitleKind(result.Query)} '{result.Query.SearchString}'");
        writer.WriteLine(ResultPageHtml.Summary(result));
        foreach (string problem in result.Problems)
        {
            writer.WriteLine(problem);
        }
        bool withLines = MatchStops.Exist(result, view);
        writer.WriteLine();
        foreach (FileResult file in result.Files)
        {
            // Without lines the paths are the content.
            if (view.ShowFileNames || !withLines)
            {
                writer.WriteLine(file.Path);
            }
            if (!withLines)
            {
                continue;
            }
            foreach (ResultPageHtml.ShownLine shown in ResultPageHtml.LinesOf(file, view))
            {
                if (shown.GapBefore)
                {
                    writer.WriteLine("--");
                }
                string number = view.ShowLineNumbers ? ResultPageHtml.LineNumber(shown.LineNumber) + (shown.Match is null ? "- " : ": ") : "";
                writer.WriteLine(number + LineText(shown, view));
            }
            writer.WriteLine();
        }
    }

    private static string LineText(ResultPageHtml.ShownLine shown, ResultViewOptions view)
    {
        if (shown.Match is not LineMatch match)
        {
            return view.ShowWhitespace ? shown.Text : ResultPageHtml.ReduceBlanks(shown.Text);
        }
        LineMatch line = view.ShowWhitespace ? match : ResultPageHtml.ReduceBlanks(match);
        return view.ShowWholeLine || line.Hits.Count == 0
            ? line.Text
            : string.Join(ResultPageHtml.HitSeparator, line.Hits.Select(hit => line.Text.Substring(hit.Start, hit.Length)));
    }

    /// <summary>
    /// Writes a file completely or not at all: <paramref name="write"/> gets the path of a temporary file next to it, which
    /// then takes the place of <paramref name="path"/>. On an error an existing file stays as it was.
    /// </summary>
    /// <exception cref="IOException">The file can't be written.</exception>
    /// <exception cref="UnauthorizedAccessException">No right to write there.</exception>
    public static async Task WriteFileAsync(string path, Func<string, Task> write)
    {
        string temporary = $"{path}.{Guid.NewGuid():N}.tmp";
        try
        {
            await write(temporary);
            File.Move(temporary, path, overwrite: true);
        }
        catch
        {
            try
            {
                File.Delete(temporary);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // The first error is the interesting one.
            }
            throw;
        }
    }

    /// <summary>Encoding of the text and HTML files: UTF-8 with mark, so every program reads umlauts correctly.</summary>
    public static Encoding Encoding { get; } = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true);
}
