namespace Copilot.Modules.Tasks.History.Releases;

public sealed record ReleaseDraftInput(Guid WorkspaceId, Guid? ProjectId, string Version, string Title, string Body, string ManualNotes);
