using Copilot.Harness;

namespace Copilot.Modules.Runs.Mcp;

/// <summary>MCP-06: a chat message of an app's own conversation (Claude Code hook, Codex notify) stored in its
/// session.</summary>
public sealed record ExternalMessage(string RunId, long Seq, DateTimeOffset At, string Role, string Text, string ClientSession) : RunEvent(RunId, Seq, At);
