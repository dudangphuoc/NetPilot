namespace Copilot.Modules.Knowledge.Connectors;

public sealed record ConnectorLimits(int MaxListed, int MaxFileBytes, long MaxArchiveBytes, long MaxExpandedBytes, int MaxArchiveEntries, int MaxPages);
