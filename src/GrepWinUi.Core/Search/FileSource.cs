using System.IO.Compression;

namespace GrepWinUi.Core.Search;

/// <summary>
/// Reads files by path, ordinary ones and files inside a ZIP file (<see cref="ZipFiles"/>). Keeps the last archive
/// open, so the files of one archive are read quickly one after the other. For one thread; dispose at the end.
/// </summary>
public sealed class FileSource : IDisposable
{
    private string? _archivePath;
    private ZipArchive? _archive;
    private Dictionary<string, ZipArchiveEntry> _entries = [];

    /// <summary>Opens a file for reading from its start.</summary>
    /// <param name="path">Path of an ordinary file or a file inside a ZIP file.</param>
    /// <param name="share">Access others may have meanwhile (ordinary files).</param>
    /// <remarks>Throws an exception of <see cref="ZipFiles.IsReadError"/> when the file can't be read.</remarks>
    public Stream Open(string path, FileShare share = FileShare.ReadWrite) =>
        ZipFiles.Split(path) is var (archive, inside)
            ? Entry(archive, inside).Open()
            : new FileStream(path, FileMode.Open, FileAccess.Read, share);

    /// <summary>Text or binary and the encoding, from the first bytes of the file.</summary>
    public FileKind DetectKind(string path)
    {
        using Stream stream = Open(path);
        return FileKind.DetectStream(stream);
    }

    /// <summary>True when the file exists (inside a ZIP file: when the archive can be read and has it).</summary>
    public bool Exists(string path)
    {
        if (ZipFiles.Split(path) is not var (archive, inside))
        {
            return File.Exists(path);
        }
        try
        {
            Entry(archive, inside);
            return true;
        }
        catch (Exception ex) when (ZipFiles.IsReadError(ex))
        {
            return false;
        }
    }

    /// <summary>Unpacked size and time of the last change (local time).</summary>
    public (long Size, DateTime Modified) SizeAndTime(string path)
    {
        if (ZipFiles.Split(path) is var (archive, inside))
        {
            ZipArchiveEntry entry = Entry(archive, inside);
            return (entry.Length, entry.LastWriteTime.DateTime);
        }
        FileInfo info = new(path);
        return (info.Length, info.LastWriteTime);
    }

    /// <summary>Closes the archive that is still open.</summary>
    public void Dispose()
    {
        _archive?.Dispose();
        _archive = null;
        _archivePath = null;
        _entries = [];
    }

    private ZipArchiveEntry Entry(string archive, string inside)
    {
        if (!string.Equals(_archivePath, archive, StringComparison.OrdinalIgnoreCase))
        {
            Dispose();
            _archive = ZipFiles.Open(archive);
            foreach (ZipArchiveEntry entry in _archive.Entries)
            {
                if (ZipFiles.InsidePath(entry) is string path)
                {
                    _entries.TryAdd(path, entry);
                }
            }
            _archivePath = archive;
        }
        return _entries.TryGetValue(inside, out ZipArchiveEntry? found)
            ? found.IsEncrypted ? throw new IOException("protected with a password") : found
            : throw new FileNotFoundException($"'{inside}' is not in the ZIP file.");
    }
}
