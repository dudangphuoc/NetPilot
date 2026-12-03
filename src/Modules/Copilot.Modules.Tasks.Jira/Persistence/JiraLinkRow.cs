namespace Copilot.Modules.Tasks.Jira.Persistence;

public sealed record JiraLinkRow(Guid Id, Guid ConnectionId, string JiraId, string JiraKey, Guid ItemId, DateTimeOffset JiraUpdated, string Base,
    DateTimeOffset SyncedAt, string? Conflict);
