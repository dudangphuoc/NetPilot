namespace Copilot.Modules.Knowledge.Context;

public sealed record ContextHit(ContextEntry Entry, double Score, string Snippet);
