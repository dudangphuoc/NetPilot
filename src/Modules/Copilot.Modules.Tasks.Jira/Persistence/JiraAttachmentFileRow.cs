namespace Copilot.Modules.Tasks.Jira.Persistence;

public sealed record JiraAttachmentFileRow(string ExternalId, Guid FileId, bool Live);
