namespace Copilot.Modules.Knowledge.Persistence;

public sealed record ConnectorSourceRow(Guid Id, string ExternalId, string Version, string DocumentSha256, string Status, Guid FileId, Guid CreatedBy);
