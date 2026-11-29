namespace Copilot.Modules.Knowledge.Persistence;

public sealed record SourceCountsRow(int Workspace, int Private, int Threads, int Instance, int Chunks);
