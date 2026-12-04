namespace Copilot.Modules.Tasks.Attachments;

public sealed record AttachmentRow(Guid Id, Guid ItemId, Guid FileId, string Name, string MediaType, int SizeBytes, bool Inline, Guid? CreatedBy,
    DateTimeOffset CreatedAt);
