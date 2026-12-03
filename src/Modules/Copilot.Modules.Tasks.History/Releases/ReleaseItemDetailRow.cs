namespace Copilot.Modules.Tasks.History.Releases;

public sealed record ReleaseItemDetailRow(Guid ItemId, string Key, string Title, string Description, string WorklogNotes);
