using CompressedFileViewer.PluginInfrastructure;
using CompressedFileViewer.Settings;
using System.IO;
using System.Text;

namespace CompressedFileViewer;
internal class FileHelper
{
    private static readonly Dictionary<IntPtr, Position> cursorPosition = [];
    private static readonly Dictionary<IntPtr, CompressionSettings?> compressionBeforeSave = [];
    private static readonly HashSet<IntPtr> snapshots = [];
    private static readonly HashSet<IntPtr> saving = [];
    private static readonly HashSet<IntPtr> failedSaves = [];
    private static Preferences Preferences => Plugin.Preferences;
    private static FileTracker FileTracker => Plugin.FileTracker;
    private static NotepadPPGateway NppGateway => Plugin.NppGateway;

    public static void OpenFile(ScNotification notification)
    {
        string path = NppGateway.GetFilePath(notification.Header.IdFrom);
        CompressionSettings? sourceCompression = Preferences.GetCompressionBySuffix(NppGateway.GetFilePath(notification.Header.IdFrom));
        using MemoryStream gzContentStream = CompressionHelper.GetContentStream(notification, path);
        Logging.LogTree logEntry = new($"File opened: {path}");
        if (snapshots.Remove(notification.Header.IdFrom) && TrackSnapshot(notification.Header.IdFrom, path, sourceCompression))
        {
            _ = logEntry.AppendMessage("Unsaved changes restored");
            Logging.Log(logEntry);
            return;
        }
        if (sourceCompression != null)
        {
            Logging.LogTree subTree = logEntry.AppendMessage(sourceCompression.AlgorithmName);
            if (gzContentStream.Length == 0) // Empty file:
            {
                Logging.Log(logEntry);
                Encoding encoding = CompressionHelper.ResetEncoding();
                FileTracker.Include(notification.Header.IdFrom, path, encoding, sourceCompression);
                return;
            }
            Encoding? enc = CompressionHelper.TryDecompress(gzContentStream, sourceCompression, true);
            if (enc != null)
            { // was able to decompress
                Logging.Log(logEntry);
                FileTracker.Include(notification.Header.IdFrom, path, enc, sourceCompression);
                return;
            }
            _ = subTree.AppendMessage("Failed to decompress");
        }
        if (Preferences.DecompressAll && gzContentStream.Length > 0)
        {
            Logging.LogTree subTree = logEntry.AppendMessage("Trying all supported compressions");
            foreach (CompressionSettings compression in Preferences.ActiveCompressionAlgorithms)
            {
                _ = gzContentStream.Seek(0, SeekOrigin.Begin);
                Encoding? enc = CompressionHelper.TryDecompress(gzContentStream, compression,false);
                if (enc != null)
                { // was able to decompress
                    _ = subTree.AppendMessage($"Compression found: {compression.AlgorithmName}");
                    Logging.Log(logEntry);
                    FileTracker.Include(notification.Header.IdFrom, path, enc, compression);
                    return;
                }
            }
            _ = logEntry.AppendMessage("no compression found");
        }
        Logging.Log(logEntry);
        // no compression found:
        if (sourceCompression != null) // could not compress file although it has a specifix suffix -> exclude this file
            FileTracker.Exclude(notification.Header.IdFrom, path);
    }

    /// <summary>
    /// Notepad++ restored a file with unsaved changes. The text is not compressed, but the file is.
    /// </summary>
    public static void SnapshotLoaded(IntPtr id) => snapshots.Add(id);

    private static bool TrackSnapshot(IntPtr id, string path, CompressionSettings? sourceCompression)
    {
        byte[]? file = ReadFile(path);
        if (file == null || file.Length == 0) return false;

        List<CompressionSettings> candidates = [];
        if (sourceCompression != null)
            candidates.Add(sourceCompression);
        if (Preferences.DecompressAll)
            candidates.AddRange(Preferences.ActiveCompressionAlgorithms.Where(alg => alg != sourceCompression));

        foreach (CompressionSettings compression in candidates)
            try
            {
                using MemoryStream content = CompressionHelper.Decode(new MemoryStream(file), compression);
                if (content.Length == 0 && compression != sourceCompression) continue;
                Encoding encoding = CompressionHelper.DecodeText(content.GetBuffer().AsSpan(0, (int)content.Length), out _);
                _ = CompressionHelper.ResetEncoding();
                FileTracker.Include(id, path, encoding, compression);
                return true;
            }
            catch
            {
                // not compressed with this algorithm
            }
        return false;
    }

    /// <summary>
    /// Decompresses a tracked file again if Notepad++ has reloaded it. There is no notification for that,
    /// but afterwards the document contains exactly the bytes of the file.
    /// </summary>
    public static void CheckReloaded(IntPtr id)
    {
        CompressionSettings? compression = FileTracker.GetCompressor(id);
        if (compression == null || saving.Contains(id) || NppGateway.GetCurrentBufferId() != id) return;
        ScintillaGateway scintillaGateway = Plugin.ScintillaGateway;
        string path = NppGateway.GetFilePath(id);
        FileInfo info = new(path);
        if (scintillaGateway.GetModify() || !info.Exists || info.Length == 0 || info.Length != scintillaGateway.GetLength()) return;

        using MemoryStream content = CompressionHelper.GetCurrentContentStream();
        if (!content.GetBuffer().AsSpan(0, (int)content.Length).SequenceEqual(ReadFile(path))) return;

        Encoding? encoding = CompressionHelper.TryDecompress(content, compression, true);
        if (encoding == null) return;
        Logging.Log($"File reloaded: {path}", compression.AlgorithmName);
        FileTracker.Include(id, path, encoding, compression);
    }

    private static byte[]? ReadFile(string path)
    {
        try
        {
            using FileStream stream = new(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using MemoryStream content = new();
            stream.CopyTo(content);
            return content.ToArray();
        }
        catch (Exception ex)
        {
            Logging.Log(ex);
            return null;
        }
    }

    public static void BeforeSave(ScNotification notification)
    {
        IntPtr id = notification.Header.IdFrom;
        string path = NppGateway.GetFilePath(id);
        CompressionSettings? compr = GetFileCompression(id);

        // store the current compression settings
        compressionBeforeSave[id] = compr;
        _ = saving.Add(id);
        _ = failedSaves.Remove(id);

        if (compr == null) return;

        using MemoryStream contentStream = CompressionHelper.GetContentStream(notification, path); // activates the file
        ScintillaGateway scintillaGateway = Plugin.ScintillaGateway;
        cursorPosition[id] = scintillaGateway.GetCurrentPos();

        try
        {
            Encoding fileEncoding = FileTracker.GetEncoding(id) ?? CompressionHelper.ResetEncoding();
            using MemoryStream encodedContentStream = CompressionHelper.Encode(contentStream, ref fileEncoding, compr);
            if (FileTracker.IsIncluded(id))
                FileTracker.Include(id, FileTracker.GetStoredPath(id) ?? path, fileEncoding, compr);

            scintillaGateway.BeginUndoAction();
            CompressionHelper.SetEncodedText(encodedContentStream);
            scintillaGateway.EndUndoAction();
        }
        catch (Exception ex)
        {
            // the document is unchanged, so there is nothing to undo after saving
            _ = failedSaves.Add(id);
            Logging.Log(ex);
            _ = System.Windows.MessageBox.Show($"The file could not be compressed with {compr.AlgorithmName} and is saved uncompressed:\n{path}\n\n{ex.Message}", Plugin.PluginName, System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
    }

    private static CompressionSettings? GetFileCompression(IntPtr idFrom)
    {
        string path = NppGateway.GetFilePath(idFrom);


        if (FileTracker.IsExcluded(idFrom))
            return null; // file excluded

        if (Preferences.GetCompressionBySuffix(path) == null && !FileTracker.IsIncluded(idFrom))
            return null; // neither suffix nor included -> no compression, nothing to do

        // either suffix or included:
        CompressionSettings? compr = FileTracker.GetCompressor(idFrom);
        compr ??= Preferences.GetCompressionBySuffix(NppGateway.GetFilePath(idFrom));

        return compr;
    }

    private static CompressionSettings? ShouldBeCompressed(ScNotification notification)
    {
        string newPath = NppGateway.GetFilePath(notification.Header.IdFrom);

        // no path change -> file tracked
        string? oldPath = FileTracker.GetStoredPath(notification.Header.IdFrom);
        if (newPath == oldPath)
        {
            if (FileTracker.IsIncluded(notification.Header.IdFrom)) // is tracked, so compress
                return FileTracker.GetCompressor(notification.Header.IdFrom);
            if (FileTracker.IsExcluded(notification.Header.IdFrom)) // is excluded, so don't compress
                return null;
            return Preferences.GetCompressionBySuffix(newPath); // no manually set information, store iff gz-suffix (should be tracked then, but who knows) 
        }

        // path changed

        // compression based on suffix changed: return compression for new path
        if (Preferences.GetCompressionBySuffix(oldPath) != Preferences.GetCompressionBySuffix(newPath))
            return Preferences.GetCompressionBySuffix(newPath);

        // same suffix type:

        // from gz to gz or non gz to non gz, use tracker

        if (FileTracker.IsIncluded(notification.Header.IdFrom))
            return FileTracker.GetCompressor(notification.Header.IdFrom);

        if (FileTracker.IsExcluded(notification.Header.IdFrom))
            return null;

        // not tracked -> go by suffix, should always return false, since gz-files should always be tracked
        return Preferences.GetCompressionBySuffix(newPath);
    }

    public static void Remove(IntPtr idFrom)
    {
        FileTracker.Remove(idFrom);
        _ = cursorPosition.Remove(idFrom);
        _ = compressionBeforeSave.Remove(idFrom);
        _ = snapshots.Remove(idFrom);
        _ = saving.Remove(idFrom);
        _ = failedSaves.Remove(idFrom);
    }

    public static void FileSaved(ScNotification notification)
    {
        try
        {
            AfterSave(notification);
        }
        finally
        {
            _ = saving.Remove(notification.Header.IdFrom);
        }
    }

    private static void AfterSave(ScNotification notification)
    {
        if (failedSaves.Remove(notification.Header.IdFrom)) return;

        string path = NppGateway.GetFilePath(notification.Header.IdFrom);
        CompressionSettings? targetCompression = ShouldBeCompressed(notification);
        CompressionSettings? oldCompressed = compressionBeforeSave.TryGetValue(notification.Header.IdFrom, out CompressionSettings? value) ? value : null;

        if (oldCompressed == null && targetCompression == null) return;

        NppGateway.SwitchToFile(path);
        ScintillaGateway scintillaGateway = Plugin.ScintillaGateway;

        if (oldCompressed != targetCompression)
        {
            // save again, but update file tracker based on toCompressed
            if (oldCompressed != null)
            {
                scintillaGateway.Undo(); //undo compression
                scintillaGateway.GotoPos(cursorPosition[notification.Header.IdFrom]);
                scintillaGateway.EmptyUndoBuffer();
            }
            Encoding? encoding = FileTracker.GetEncoding(notification.Header.IdFrom);
            if (targetCompression != null)
                FileTracker.Include(notification.Header.IdFrom, path, encoding ?? CompressionHelper.ResetEncoding(), targetCompression);
            else
            {
                FileTracker.Exclude(notification.Header.IdFrom, path);
                if (encoding != null)
                    CompressionHelper.SetEncoding(encoding);
            }
            NppGateway.MakeCurrentBufferDirty();
            NppGateway.SaveCurrentFile();
            return;
        }

        if (oldCompressed != null) // if compressed we need to undo the changes
        {
            scintillaGateway.Undo();
            scintillaGateway.GotoPos(cursorPosition[notification.Header.IdFrom]);

            scintillaGateway.EmptyUndoBuffer();
            scintillaGateway.SetSavePoint();
            scintillaGateway.SetSavePoint();

        }
    }

}
