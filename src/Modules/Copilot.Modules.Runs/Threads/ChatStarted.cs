namespace Copilot.Modules.Runs.Threads;

public sealed record ChatStarted(string RunId, Guid ThreadId, Guid UserMessageId);
