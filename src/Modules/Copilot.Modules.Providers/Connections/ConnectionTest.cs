namespace Copilot.Modules.Providers.Connections;

/// <summary>Outcome of TestConnection: Code is a Copilot provider code when Ok is false.</summary>
public sealed record ConnectionTest(bool Ok, string Code, string Message, long LatencyMs);
