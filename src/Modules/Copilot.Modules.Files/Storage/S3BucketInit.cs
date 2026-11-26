using Microsoft.Extensions.Hosting;

namespace Copilot.Modules.Files.Storage;

/// <summary>Files:S3:CreateBucket = true: creates the bucket once at start (MinIO, local stacks).</summary>
public sealed class S3BucketInit(IFileBlobStore blobs) : IHostedService
{
    public Task StartAsync(CancellationToken ct) => blobs is S3BlobStore s3 ? s3.EnsureBucketAsync(ct) : Task.CompletedTask;

    public Task StopAsync(CancellationToken ct) => Task.CompletedTask;
}
