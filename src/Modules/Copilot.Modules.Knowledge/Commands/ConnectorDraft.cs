namespace Copilot.Modules.Knowledge.Commands;

public sealed record ConnectorDraft(Guid? Id, string Name, string Kind, string Scope, IReadOnlyDictionary<string, string> Config, string Secret, string Cron,
    string Timezone, bool Enabled, bool KeepDeleted, int MaxDocuments, string Target = "", Guid? ContextPackId = null);
