namespace Copilot.Modules.Tasks.Access;

public sealed record InviteAccepted(Guid ProjectId, Guid WorkspaceId, string Role);
