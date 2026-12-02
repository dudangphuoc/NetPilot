using System.Buffers;

namespace Copilot.Modules.Knowledge.Connectors;

public static class ConnectorIo
{
    private const int BlockSize = 81920;
    private static readonly TimeSpan DefaultTimeout = TimeSpan.FromMinutes(2);

    public static async Task<byte[]> ReadAllAsync(Stream stream, long limit, CancellationToken ct, TimeSpan timeout = default)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
        deadline.CancelAfter(timeout > TimeSpan.Zero ? timeout : DefaultTimeout);
        try { return await ReadBoundedAsync(stream, limit, deadline.Token); }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            throw new InvalidOperationException("KNOWLEDGE_CONNECTOR_SOURCE: reading the document took too long");
        }
    }

    private static async Task<byte[]> ReadBoundedAsync(Stream stream, long limit, CancellationToken ct)
    {
        var buffer = ArrayPool<byte>.Shared.Rent(BlockSize);
        try
        {
            using var output = new MemoryStream();
            int read;
            while ((read = await stream.ReadAsync(buffer.AsMemory(0, BlockSize), ct)) > 0)
            {
                if (output.Length + read > limit)
                    throw new InvalidOperationException($"KNOWLEDGE_CONNECTOR_LIMIT: more than {limit} bytes");
                output.Write(buffer, 0, read);
            }
            return output.ToArray();
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }
}
