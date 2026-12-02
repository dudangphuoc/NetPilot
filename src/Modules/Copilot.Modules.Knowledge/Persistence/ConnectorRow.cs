namespace Copilot.Modules.Knowledge.Persistence;

public sealed record ConnectorRow(Guid Id, Guid WorkspaceId, string Kind, string Scope, string Name, string Config, byte[]? Secret, int? KeyVersion,
    string SecretHint, string Cron, string Timezone, bool Enabled, bool KeepDeleted, int MaxDocuments, Guid? OwnerUserId, Guid CreatedBy,
    DateTimeOffset? NextRunAt, DateTimeOffset? RunRequestedAt, DateTimeOffset? LockedAt, Guid? LeaseId, string Cursor, DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt, int Documents, string Target, Guid? ContextPackId);
