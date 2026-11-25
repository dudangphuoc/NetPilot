using Copilot.Cqrs;

namespace Copilot.Modules.Identity.Access;

/// <summary>Scoped, settable implementation of ICurrentUser.</summary>
public sealed class CurrentUser : ICurrentUser
{
    public Guid? UserId { get; private set; }

    public bool IsInstanceAdmin { get; private set; }

    public bool IsSystem { get; private set; }

    public Guid? KeyWorkspaceId { get; private set; }

    public Guid? SessionId { get; private set; }

    public void SignIn(Guid userId, bool isInstanceAdmin, Guid? keyWorkspaceId, Guid? sessionId = null)
    {
        SessionId = sessionId;
        UserId = userId;
        IsInstanceAdmin = isInstanceAdmin;
        KeyWorkspaceId = keyWorkspaceId;
    }

    public void AsSystem() => IsSystem = true;

    public Guid RequireUser() => UserId ?? throw new UnauthenticatedException("IAM_UNAUTHENTICATED", "Sign in or send an API key");
}
