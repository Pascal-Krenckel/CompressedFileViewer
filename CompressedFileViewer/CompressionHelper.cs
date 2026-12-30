using CompressedFileViewer.PluginInfrastructure;
using CompressedFileViewer.Settings;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace CompressedFileViewer;
public static class CompressionHelper
{
    private static MemoryStream GetContentStream(IntPtr idFrom, string path)
    {
        Plugin.NppGateway.SwitchToFile(path, idFrom);
        ScintillaGateway scintilla = Plugin.ScintillaGateway;
        int data_length = scintilla.GetLength();
        if (data_length <= 0)
            return new MemoryStream();

        nint pData = scintilla.GetCharacterPointer();
        if (pData == IntPtr.Zero)
            return new MemoryStream();
        MemoryStream memoryStream = new(data_length);
        memoryStream.SetLength(data_length);
        Marshal.Copy(pData, memoryStream.GetBuffer(), 0, data_length);
        return memoryStream;
    }

    internal static MemoryStream GetContentStream(ScNotification notification, string path) => GetContentStream(notification.Header.IdFrom, path);

    internal static MemoryStream GetCurrentContentStream()
    {
        ScintillaGateway scintilla = Plugin.ScintillaGateway;
        int data_length = scintilla.GetLength();
        if (data_length <= 0)
            return new MemoryStream();

        nint pData = scintilla.GetCharacterPointer();
        if (pData == IntPtr.Zero)
            return new MemoryStream();
        MemoryStream memoryStream = new();
        memoryStream.SetLength(data_length);
        Marshal.Copy(pData, memoryStream.GetBuffer(), 0, data_length);
        return memoryStream;
    }

    internal static MemoryStream Decode(Stream gzStream, CompressionSettings compression)
    {
        MemoryStream decodedStream = new();
        compression.Decompress(gzStream, decodedStream);
        return decodedStream;
    }

    private static readonly UTF8Encoding Utf8 = new(false);

    /// <summary>
    /// The encoding that Notepad++ calls ANSI: the code page of the system.
    /// </summary>
    internal static Encoding Ansi { get; } = CodePagesEncodingProvider.Instance.GetEncoding(0) ?? Utf8;

    internal static bool IsAnsi(Encoding encoding) => encoding.CodePage == Ansi.CodePage && Ansi.CodePage != Utf8.CodePage;

    internal static Encoding ToEncoding(NppEncoding nppEncoding) => nppEncoding switch
    {
        NppEncoding.UTF16_LE => new UnicodeEncoding(false, true),
        NppEncoding.UTF16_LE_NoBOM => new UnicodeEncoding(false, false),
        NppEncoding.UTF8_BOM => new UTF8Encoding(true),
        NppEncoding.ANSI => Ansi,
        NppEncoding.UTF16_BE => new UnicodeEncoding(true, true),
        NppEncoding.UTF16_BE_NoBOM => new UnicodeEncoding(true, false),
        _ => Utf8,
    };

    /// <summary>
    /// The encoding of the bytes in the current document. Scintilla only uses UTF-8 and ANSI.
    /// </summary>
    private static Encoding GetDocumentEncoding() => Plugin.ScintillaGateway.GetCodePage() == Utf8.CodePage ? Utf8 : Ansi;

    private static byte[] ConvertStrict(Encoding from, Encoding to, ReadOnlySpan<byte> bytes)
    {
        from = (Encoding)from.Clone();
        from.DecoderFallback = DecoderFallback.ExceptionFallback;
        to = (Encoding)to.Clone();
        to.EncoderFallback = EncoderFallback.ExceptionFallback;
        return to.GetBytes(from.GetString(bytes));
    }

    /// <summary>
    /// Converts the content of a file to UTF-8 without a byte order mark.
    /// </summary>
    /// <param name="content">The content of the file.</param>
    /// <param name="utf8">The text as UTF-8.</param>
    /// <returns>The encoding of the file. Files that are neither valid UTF-8 nor start with a byte order mark are ANSI.</returns>
    internal static Encoding DecodeText(ReadOnlySpan<byte> content, out byte[] utf8)
    {
        Encoding encoding = BOMDetector.GetEncoding(content) switch
        {
            BOM.UTF8 => new UTF8Encoding(true),
            BOM.UTF16LE => new UnicodeEncoding(false, true),
            BOM.UTF16BE => new UnicodeEncoding(true, true),
            BOM.UTF32LE => new UTF32Encoding(false, true),
            BOM.UTF32BE => new UTF32Encoding(true, true),
            _ => Utf8,
        };
        try
        {
            utf8 = ConvertStrict(encoding, Utf8, content[encoding.Preamble.Length..]);
            return encoding;
        }
        catch (ArgumentException) // invalid bytes: they would be lost, so read the file as ANSI
        {
            utf8 = Encoding.Convert(Ansi, Utf8, content.ToArray());
            return Ansi;
        }
    }

    /// <summary>
    /// Replaces the text of the current document, even if it is read-only.
    /// </summary>
    private static void ReplaceText(ReadOnlySpan<byte> bytes)
    {
        ScintillaGateway scintillaGateway = Plugin.ScintillaGateway;
        bool readOnly = scintillaGateway.GetReadOnly();
        if (readOnly)
            scintillaGateway.SetReadOnly(false);
        scintillaGateway.ClearAll();
        scintillaGateway.AddText(bytes);
        if (readOnly)
            scintillaGateway.SetReadOnly(true);
    }

    internal static Encoding SetDecodedText(MemoryStream decodedContentStream)
    {
        Encoding encoding = DecodeText(decodedContentStream.GetBuffer().AsSpan(0, (int)decodedContentStream.Length), out byte[] utf8);
        Plugin.ScintillaGateway.SetCodePage(Utf8.CodePage);
        ReplaceText(utf8);
        // Notepad++ guessed the line ending from the compressed bytes, so set it from the text
        Plugin.NppGateway.SetBufferEolFormat(Plugin.NppGateway.GetCurrentBufferId(), DetectEol(utf8));
        return encoding;
    }

    /// <summary>The first line ending decides, as in Notepad++. Text without one gets the Windows format.</summary>
    private static EolFormat DetectEol(ReadOnlySpan<byte> text)
    {
        int index = text.IndexOfAny((byte)'\r', (byte)'\n');
        if (index < 0)
            return EolFormat.Windows;
        if (text[index] == '\n')
            return EolFormat.Unix;
        return index + 1 < text.Length && text[index + 1] == '\n' ? EolFormat.Windows : EolFormat.MacOs;
    }

    internal static NppEncoding ToNppEncoding(Encoding encoding) => encoding.CodePage switch
    {
        // UTF-8
        65001 => encoding.GetPreamble().Length == 0 ? NppEncoding.UTF8 : NppEncoding.UTF8_BOM,
        // utf-16be
        1201 => NppEncoding.UTF16_BE,
        // utf-16le
        1200 => NppEncoding.UTF16_LE,
        // default
        _ => IsAnsi(encoding) ? NppEncoding.ANSI : NppEncoding.UTF8,
    };


    internal static void SetEncodedText(MemoryStream encodedContentStream) => ReplaceText(encodedContentStream.GetBuffer().AsSpan(0, (int)encodedContentStream.Length));

    /// <summary>
    /// Compresses the text of the current document.
    /// </summary>
    /// <param name="stream">The text of the current document.</param>
    /// <param name="dstEncoding">The encoding of the file. Changed to UTF-8 if the encoding doesn't support all characters.</param>
    /// <param name="compression">The compression to use.</param>
    internal static MemoryStream Encode(MemoryStream stream, ref Encoding dstEncoding, CompressionSettings compression)
    {
        Encoding srcEncoding = GetDocumentEncoding();
        ReadOnlySpan<byte> text = stream.GetBuffer().AsSpan(0, (int)stream.Length);
        byte[] buffer;
        if (srcEncoding.CodePage == dstEncoding.CodePage)
            buffer = text.ToArray();
        else
            try
            {
                buffer = ConvertStrict(srcEncoding, dstEncoding, text);
            }
            catch (ArgumentException)
            {
                dstEncoding = Utf8;
                buffer = Encoding.Convert(srcEncoding, dstEncoding, text.ToArray());
            }

        MemoryStream encodedStream = new();
        using (Stream compressionStream = compression.GetCompressionStream(encodedStream))
        {
            compressionStream.Write(dstEncoding.Preamble);
            compressionStream.Write(buffer, 0, buffer.Length);
        }
        return encodedStream;
    }

    /// <summary>
    /// Changes the current document to UTF-8, because Notepad++ saves the compressed data unchanged only in this encoding.
    /// </summary>
    /// <returns>The previous encoding of the document.</returns>
    internal static Encoding ResetEncoding()
    {
        NotepadPPGateway gateway = Plugin.NppGateway;
        Encoding encoding = ToEncoding((NppEncoding)gateway.GetBufferEncoding(gateway.GetCurrentBufferId()));
        ChangeDocumentEncoding(Utf8, NppEncoding.UTF8);
        return encoding;
    }

    /// <summary>
    /// Changes the encoding of the current document, but not its text.
    /// </summary>
    internal static void SetEncoding(Encoding encoding)
    {
        NppEncoding nppEncoding = ToNppEncoding(encoding);
        ChangeDocumentEncoding(nppEncoding == NppEncoding.ANSI ? Ansi : Utf8, nppEncoding);
    }

    private static void ChangeDocumentEncoding(Encoding documentEncoding, NppEncoding nppEncoding)
    {
        ScintillaGateway scintillaGateway = Plugin.ScintillaGateway;
        Encoding oldEncoding = GetDocumentEncoding();
        using MemoryStream content = GetCurrentContentStream();
        byte[] text = content.ToArray();
        byte[]? converted = null;
        if (oldEncoding.CodePage != documentEncoding.CodePage)
            try
            {
                converted = ConvertStrict(oldEncoding, documentEncoding, text);
            }
            catch (ArgumentException) when (nppEncoding == NppEncoding.ANSI) // ANSI doesn't support all characters
            {
                documentEncoding = Utf8;
                nppEncoding = NppEncoding.UTF8;
            }

        int position = scintillaGateway.GetCurrentPos().Value;
        Plugin.NppGateway.SendMenuEncoding(nppEncoding);
        scintillaGateway.SetCodePage(documentEncoding.CodePage == Utf8.CodePage ? Utf8.CodePage : Ansi.IsSingleByte ? 0 : Ansi.CodePage);
        if (converted == null || converted.AsSpan().SequenceEqual(text))
            return;

        ReplaceText(converted);
        scintillaGateway.EmptyUndoBuffer(); // the old steps contain text in the old encoding
        scintillaGateway.GotoPos(new Position(Encoding.Convert(oldEncoding, documentEncoding, text, 0, Math.Min(position, text.Length)).Length));
    }

    public static void SetCompression(FileTracker fileTracker, IntPtr bufferId, CompressionSettings? compressor)
    {
        if (null == compressor)
        {
            Encoding? encoding = fileTracker.GetEncoding(bufferId);
            fileTracker.Exclude(bufferId, Plugin.NppGateway.GetFilePath(bufferId));
            if (encoding != null)
                SetEncoding(encoding);
            Plugin.NppGateway.MakeCurrentBufferDirty();
        }
        else
        {
            Encoding encoding = fileTracker.GetEncoding(bufferId) ?? CompressionHelper.ResetEncoding();
            fileTracker.Include(bufferId, Plugin.NppGateway.GetFilePath(bufferId), encoding, compressor);
            Plugin.NppGateway.MakeCurrentBufferDirty();
        }
    }

    public static Encoding? TryDecompress(Stream contentStream, CompressionSettings compression, bool allowEmptyOutput)
    {
        try
        {
            using MemoryStream decodedContentStream = CompressionHelper.Decode(contentStream, compression);
            if (!allowEmptyOutput && decodedContentStream.Length == 0)
                return null;
            

            Encoding encoding = CompressionHelper.SetDecodedText(decodedContentStream);

            Plugin.NppGateway.SendMenuEncoding(NppEncoding.UTF8);
            ScintillaGateway scintilla = Plugin.ScintillaGateway;
            scintilla.GotoPos(new Position(0));
            scintilla.EmptyUndoBuffer();
            scintilla.SetSavePoint();
            return encoding;
        }
        catch
        {
            return null;
        }
    }


}
