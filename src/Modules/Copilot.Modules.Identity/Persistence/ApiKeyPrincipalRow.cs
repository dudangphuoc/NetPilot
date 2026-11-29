namespace Copilot.Modules.Identity.Persistence;

public sealed record ApiKeyPrincipalRow(Guid KeyId, Guid UserId, Guid? KeyWorkspaceId, bool IsInstanceAdmin);
