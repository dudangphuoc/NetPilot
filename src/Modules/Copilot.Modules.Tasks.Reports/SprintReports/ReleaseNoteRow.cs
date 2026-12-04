namespace Copilot.Modules.Tasks.Reports.SprintReports;

public sealed record ReleaseNoteRow(Guid WorkspaceId, Guid? ProjectId, string Note);
