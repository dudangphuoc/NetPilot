namespace Copilot.Modules.Identity.Workspaces;

public sealed record BootstrapResult(Guid UserId, Guid WorkspaceId, string ApiKey);
