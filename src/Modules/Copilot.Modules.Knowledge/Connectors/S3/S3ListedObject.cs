namespace Copilot.Modules.Knowledge.Connectors.S3;

public sealed record S3ListedObject(string Key, string ETag, long Size, string LastModified);
