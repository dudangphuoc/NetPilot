using Microsoft.Extensions.Configuration;

namespace Copilot.Modules.Files.Storage;

/// <summary>Files:S3 settings: endpoint (MinIO or AWS), bucket, region, keys; path-style addressing.</summary>
public sealed record S3Options(Uri Endpoint, string Bucket, string Region, string AccessKey, string SecretKey, string Prefix)
{
    public static S3Options From(IConfiguration section) => new(
        new Uri(section["Endpoint"] ?? throw new InvalidOperationException("Files:S3:Endpoint is not set")),
        section["Bucket"] ?? "copilot-files", section["Region"] ?? "us-east-1",
        section["AccessKey"] ?? throw new InvalidOperationException("Files:S3:AccessKey is not set"),
        section["SecretKey"] ?? throw new InvalidOperationException("Files:S3:SecretKey is not set"),
        section["Prefix"] ?? "files/");
}
