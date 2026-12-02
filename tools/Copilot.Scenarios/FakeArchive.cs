using System.Formats.Tar;
using System.IO.Compression;

namespace Copilot.Scenarios;

public static class FakeArchive
{
    public static byte[] TarGz(params (string Path, byte[] Content)[] files)
    {
        using var output = new MemoryStream();
        using (var gzip = new GZipStream(output, CompressionLevel.Fastest, leaveOpen: true))
        using (var tar = new TarWriter(gzip, TarEntryFormat.Pax, leaveOpen: true))
        {
            foreach (var (path, content) in files)
                tar.WriteEntry(new PaxTarEntry(TarEntryType.RegularFile, path) { DataStream = new MemoryStream(content) });
        }
        return output.ToArray();
    }
}
