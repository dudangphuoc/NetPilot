namespace Copilot.Modules.Knowledge.Persistence;

public sealed record ClaimedConnector(Guid Id, Guid WorkspaceId, DateTimeOffset? RunRequestedAt, string Target, Guid? ContextPackId);
