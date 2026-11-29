namespace Copilot.Modules.Knowledge.Persistence;

public sealed record HitRow(Guid Id, Guid SourceId, string SourceName, int Ordinal, string Text, double Score);
