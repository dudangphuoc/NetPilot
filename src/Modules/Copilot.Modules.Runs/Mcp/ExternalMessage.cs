using Copilot.Harness;

namespace Copilot.Modules.Runs.Mcp;

public sealed record ExternalMessage(string RunId, long Seq, DateTimeOffset At, string Role, string Text, string ClientSession) : RunEvent(RunId, Seq, At);
