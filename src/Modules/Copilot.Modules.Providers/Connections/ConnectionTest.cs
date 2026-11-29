namespace Copilot.Modules.Providers.Connections;

public sealed record ConnectionTest(bool Ok, string Code, string Message, long LatencyMs);
