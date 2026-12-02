namespace Copilot.Modules.Knowledge.Ingestion;

public sealed record QuotaLimit(long MaxChunks, long MaxPackBytes);
