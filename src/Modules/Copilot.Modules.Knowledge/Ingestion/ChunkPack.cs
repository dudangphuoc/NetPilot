using System.IO.Compression;
using System.Text;
using Copilot.Modules.Knowledge.Stores;

namespace Copilot.Modules.Knowledge.Ingestion;

public static class ChunkPack
{
    private static readonly byte[] Magic = "CKP1"u8.ToArray();
    private const int MaxStringBytes = 1 << 20;
    private const long MaxPackBytes = 1L << 30;

    public static byte[] Write(IReadOnlyList<VectorChunk> chunks)
    {
        using var output = new MemoryStream();
        using (var gzip = new GZipStream(output, CompressionLevel.Optimal, leaveOpen: true))
        using (var writer = new BinaryWriter(gzip, Encoding.UTF8))
        {
            writer.Write(Magic);
            writer.Write(chunks.Count);
            foreach (var c in chunks)
            {
                if (c.Embedding.Length != EmbeddingClient.Dimensions)
                    throw new InvalidOperationException($"embedding has {c.Embedding.Length} dims, expected {EmbeddingClient.Dimensions}");
                writer.Write(c.Id.ToByteArray());
                writer.Write(c.Ordinal);
                WriteString(writer, c.TextHash);
                WriteString(writer, c.Text);
                foreach (var v in c.Embedding) writer.Write((Half)v);
            }
        }
        return output.ToArray();
    }

    public static List<VectorChunk> Read(byte[] pack, int expected)
    {
        using var stream = new BoundedReadStream(new GZipStream(new MemoryStream(pack), CompressionMode.Decompress), MaxPackBytes);
        using var reader = new BinaryReader(stream, Encoding.UTF8);
        if (!reader.ReadBytes(Magic.Length).AsSpan().SequenceEqual(Magic)) throw new InvalidDataException("not a CKP1 chunk pack");
        var count = reader.ReadInt32();
        if (count != expected) throw new InvalidDataException($"chunk pack holds {count} chunks, its row says {expected}");
        List<VectorChunk> chunks = [with(capacity: count)];
        for (var i = 0; i < count; i++)
        {
            var id = new Guid(reader.ReadBytes(16));
            var ordinal = reader.ReadInt32();
            var hash = ReadString(reader);
            var text = ReadString(reader);
            var embedding = new float[EmbeddingClient.Dimensions];
            for (var d = 0; d < embedding.Length; d++) embedding[d] = (float)reader.ReadHalf();
            chunks.Add(new VectorChunk(id, ordinal, text, hash, embedding));
        }
        return chunks;
    }

    private static void WriteString(BinaryWriter writer, string value)
    {
        var bytes = Encoding.UTF8.GetBytes(value);
        writer.Write(bytes.Length);
        writer.Write(bytes);
    }

    private static string ReadString(BinaryReader reader)
    {
        var length = reader.ReadInt32();
        if (length is < 0 or > MaxStringBytes) throw new InvalidDataException($"chunk pack string length {length} is out of range");
        var bytes = reader.ReadBytes(length);
        if (bytes.Length != length) throw new EndOfStreamException("chunk pack is truncated");
        return Encoding.UTF8.GetString(bytes);
    }
}
