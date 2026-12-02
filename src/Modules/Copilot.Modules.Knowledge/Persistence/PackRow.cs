namespace Copilot.Modules.Knowledge.Persistence;

public sealed record PackRow(string ContentHash, int Chunks, long Bytes, string? BlobKey, byte[]? Content, DateTimeOffset CreatedAt);
