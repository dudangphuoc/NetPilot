namespace Copilot.Modules.Runs.Threads;

public sealed record ToolActivity(string CallId, string Tool, string Args, string Result, bool IsError, bool Done, string Approval);
