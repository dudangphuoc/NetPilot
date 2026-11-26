using System.Text;
using Copilot.Modules.Files.Storage;
using Npgsql;

namespace Copilot.Scenarios;

public static partial class ChatScenarios
{
    /// <summary>FIX-12: with Files:Store = s3 (CI points Files__S3__* at MinIO) the bytes go to the object store and the
    /// row keeps only the key; with the default driver they stay in the row. Reading back gives the same bytes.</summary>
    private static async Task<string?> ObjectStore(RunsFixture f)
    {
        var blobs = f.Get<IFileBlobStore>();
        if (blobs is S3BlobStore s3) await s3.EnsureBucketAsync(CancellationToken.None);
        var store = f.Get<FileStore>();
        var saved = await store.SaveAsync(f.Erin, f.Workspace, "bao-cao.txt", "text/plain", "xin chào kho đối tượng"u8.ToArray(), "generated", CancellationToken.None);
        var read = await store.GetAsync(f.Erin, saved.Id, CancellationToken.None);
        await using var conn = new NpgsqlConnection(f.Connection);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand("SELECT content IS NULL, blob_key FROM files.files WHERE id = @id", conn);
        cmd.Parameters.AddWithValue("id", saved.Id);
        await using var r = await cmd.ExecuteReaderAsync();
        await r.ReadAsync();
        var (noInline, key) = (r.GetBoolean(0), r.IsDBNull(1) ? null : r.GetString(1));
        var external = blobs is S3BlobStore;
        return Expect(Encoding.UTF8.GetString(read.Content) == "xin chào kho đối tượng", "bytes differ after the round trip")
            ?? Expect(external ? noInline && key is not null : !noInline && key is null, $"driver {blobs.GetType().Name}: inline={!noInline} key={key}");
    }
}
