using System.Globalization;
using System.IO.Compression;
using System.Text;

namespace GrepWinUi.Core.Search;

/// <summary>
/// "Search inside ZIP archives": a ZIP file is treated like a folder, a file inside has the path
/// <c>d:\data\backup.zip\src\main.cs</c>. Archives are only read, never unpacked to disk or changed.
/// </summary>
public static class ZipFiles
{
    /// <summary>Extension of the files treated as archives.</summary>
    public const string Extension = ".zip";

    /// <summary>
    /// Encoding of names in an archive without UTF-8 mark: the PC's OEM code page (as written by Windows
    /// Explorer, umlauts), UTF-8 if it is not available.
    /// </summary>
    private static readonly Encoding NameEncoding = CreateNameEncoding();

    /// <summary>True for a file name or path that ends with ".zip".</summary>
    public static bool IsArchiveName(string path) => path.EndsWith(Extension, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Splits the path of a file inside a ZIP file: the archive (an existing file) and the path inside it;
    /// null for an ordinary path (also below a real folder with a name like "x.zip").
    /// </summary>
    public static (string Archive, string Inside)? Split(string path)
    {
        string mark = Extension + "\\";
        for (int index = path.IndexOf(mark, StringComparison.OrdinalIgnoreCase); index >= 0;
             index = path.IndexOf(mark, index + 1, StringComparison.OrdinalIgnoreCase))
        {
            string archive = path[..(index + Extension.Length)];
            if (File.Exists(archive))
            {
                return (archive, path[(index + mark.Length)..]);
            }
        }
        return null;
    }

    /// <summary>True when <paramref name="path"/> is a file inside a ZIP file: it can't be edited or changed.</summary>
    public static bool IsInside(string path) => Split(path) is not null;

    /// <summary>True for errors while reading a file or an archive (damaged, password, unknown compression).</summary>
    public static bool IsReadError(Exception ex) =>
        ex is IOException or UnauthorizedAccessException or InvalidDataException or NotSupportedException;

    /// <summary>Opens an archive for reading. Throws an exception of <see cref="IsReadError"/> when it is damaged.</summary>
    internal static ZipArchive Open(string archive)
    {
        FileStream stream = new(archive, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        try
        {
            return new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: false, NameEncoding);
        }
        catch
        {
            stream.Dispose();
            throw;
        }
    }

    /// <summary>
    /// Path of an entry inside its archive with "\" as separator; null for a folder and for a path that leads
    /// out of the archive ("..").
    /// </summary>
    internal static string? InsidePath(ZipArchiveEntry entry)
    {
        string path = entry.FullName.Replace('/', '\\').TrimStart('\\');
        return path.Length == 0 || path.EndsWith('\\') || path.Split('\\').Contains("..") ? null : path;
    }

    private static Encoding CreateNameEncoding()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        try
        {
            int codePage = CultureInfo.CurrentCulture.TextInfo.OEMCodePage;
            return codePage > 1 ? Encoding.GetEncoding(codePage) : Encoding.UTF8;
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException)
        {
            return Encoding.UTF8;
        }
    }
}
