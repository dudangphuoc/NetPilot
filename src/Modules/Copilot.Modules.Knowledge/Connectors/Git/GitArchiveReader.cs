using System.Formats.Tar;
using System.IO.Compression;

namespace Copilot.Modules.Knowledge.Connectors.Git;

public sealed class GitArchiveReader : IAsyncDisposable
{
    private const long HeaderAllowancePerEntry = 4096;
    private const long HeaderAllowance = 1024 * 1024;

    private readonly ConnectorLimits limits;
    private readonly Func<string, bool> accept;
    private readonly Stream source;
    private readonly TarReader tar;
    private int entries;
    private long expanded;

    public GitArchiveReader(Stream compressed, ConnectorLimits limits, Func<string, bool> accept)
    {
        this.limits = limits;
        this.accept = accept;
        var bounded = new BoundedStream(compressed, limits.MaxArchiveBytes, "archive");
        var gzip = new GZipStream(bounded, CompressionMode.Decompress);
        var cap = limits.MaxExpandedBytes + limits.MaxArchiveEntries * HeaderAllowancePerEntry + HeaderAllowance;
        source = new BoundedStream(gzip, cap, "expanded archive");
        tar = new TarReader(source);
    }

    public async Task<GitArchiveFile?> NextAsync(CancellationToken ct)
    {
        try
        {
            while (await tar.GetNextEntryAsync(copyData: false, ct) is { } entry)
            {
                Count(entry);
                if (entry.EntryType is not (TarEntryType.RegularFile or TarEntryType.V7RegularFile)) continue;
                if (!GitArchivePath.TryNormalize(entry.Name, out var path) || !accept(path)) continue;
                var name = path[(path.LastIndexOf('/') + 1)..];
                if (entry.Length > limits.MaxFileBytes) return new GitArchiveFile(path, name, entry.Length, null);
                var content = entry.DataStream is { } data ? await ConnectorIo.ReadAllAsync(data, limits.MaxFileBytes, ct) : [];
                return new GitArchiveFile(path, name, entry.Length, content);
            }
            return null;
        }
        catch (Exception e) when (e is InvalidDataException or FormatException or EndOfStreamException or ArgumentException
                                      || e is InvalidOperationException && !e.Message.StartsWith("KNOWLEDGE_CONNECTOR_", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("KNOWLEDGE_CONNECTOR_SOURCE: the archive is not a valid tar.gz");
        }
    }

    private void Count(TarEntry entry)
    {
        if (++entries > limits.MaxArchiveEntries)
            throw new InvalidOperationException($"KNOWLEDGE_CONNECTOR_LIMIT: the archive has more than {limits.MaxArchiveEntries} entries");
        expanded += Math.Max(entry.Length, 0);
        if (expanded > limits.MaxExpandedBytes)
            throw new InvalidOperationException($"KNOWLEDGE_CONNECTOR_LIMIT: the archive expands to more than {limits.MaxExpandedBytes} bytes");
    }

    public async ValueTask DisposeAsync()
    {
        await tar.DisposeAsync();
        await source.DisposeAsync();
    }
}
