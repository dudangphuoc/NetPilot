using Copilot.Modules.Knowledge.Persistence;

namespace Copilot.Modules.Knowledge.Commands;

public sealed record ConnectorView(Guid Id, Guid WorkspaceId, string Name, string Kind, string Scope, IReadOnlyDictionary<string, string> Config,
    string SecretHint, bool HasSecret, string Cron, string Timezone, bool Enabled, bool KeepDeleted, int MaxDocuments, Guid? OwnerUserId, DateTimeOffset? NextRunAt,
    bool Running, ConnectorRunRow? LastRun, int Documents, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt, string Target, Guid? ContextPackId);
