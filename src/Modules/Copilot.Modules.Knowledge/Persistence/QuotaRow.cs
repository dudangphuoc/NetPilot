namespace Copilot.Modules.Knowledge.Persistence;

public sealed record QuotaRow(long DefaultChunks, long DefaultBytes, long? WorkspaceChunks, long? WorkspaceBytes);
