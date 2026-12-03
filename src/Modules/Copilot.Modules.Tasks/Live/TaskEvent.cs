namespace Copilot.Modules.Tasks.Live;

public sealed record TaskEvent(string WorkspaceId, string ItemId, string Kind);
