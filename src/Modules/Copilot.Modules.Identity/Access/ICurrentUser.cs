namespace Copilot.Modules.Identity.Access;

public interface ICurrentUser
{
    Guid? UserId { get; }

    bool IsInstanceAdmin { get; }

    bool IsSystem { get; }

    Guid? KeyWorkspaceId { get; }

    Guid? SessionId { get; }

    Guid RequireUser();
}
