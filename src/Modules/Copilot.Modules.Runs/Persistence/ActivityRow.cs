namespace Copilot.Modules.Runs.Persistence;

/// <summary>A stored run event of the kinds kept in the Chatbox history (reasoning, tool calls, approvals).</summary>
public sealed record ActivityRow(string RunId, string Type, string Payload);
