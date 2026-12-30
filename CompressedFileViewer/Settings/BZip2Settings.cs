using ICSharpCode.SharpZipLib.BZip2;
using System.IO;

namespace CompressedFileViewer.Settings;
[Serializable]
public class BZip2Settings : CompressionSettings
{
    public static readonly string ALGORITHM_NAME = "bzip2";
    static BZip2Settings() => isSupported = true;
    public override string AlgorithmName => ALGORITHM_NAME;
    public int CompressionLevel { get; set; } = 9;
    private static readonly bool isSupported;
    public override bool IsSupported => isSupported;

    public override Stream GetCompressionStream(Stream outStream) => new BZip2OutputStream(outStream, CompressionLevel)
    { IsStreamOwner = false };

    public override Stream GetDecompressionStream(Stream inStream) => new BZip2InputStream(inStream)
    { IsStreamOwner = false };

    /// <summary>
    /// Decompresses all parts of the file. Tools like pbzip2 write several bzip2 streams, but BZip2InputStream only reads one.
    /// </summary>
    public override void Decompress(Stream inStream, Stream outStream)
    {
        do
        {
            using Stream decompressionStream = GetDecompressionStream(inStream);
            decompressionStream.CopyTo(outStream);
        } while (HasNextStream(inStream));
    }

    private static bool HasNextStream(Stream stream)
    {
        if (!stream.CanSeek) return false;
        long position = stream.Position;
        Span<byte> header = stackalloc byte[3];
        bool isBZip2 = stream.ReadAtLeast(header, header.Length, false) == header.Length && header.SequenceEqual("BZh"u8);
        stream.Position = position;
        return isBZip2;
    }

    public override void Initialize() { }
}
