namespace Copilot.Modules.Knowledge.Persistence;

/// <summary>Number of sources per scope and indexed chunks of a workspace.</summary>
public sealed record SourceCountsRow(int Workspace, int Private, int Threads, int Instance, int Chunks);
