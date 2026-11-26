namespace Copilot.Modules.Runs.Threads;

/// <summary>A tool call of a past turn as the Chatbox shows it (arguments and result capped).</summary>
public sealed record ToolActivity(string CallId, string Tool, string Args, string Result, bool IsError, bool Done, string Approval);
