namespace Copilot.Modules.Identity.Access;

/// <summary>Principal of the current request, filled by the channel from the bearer token (or System for the
/// CLI).</summary>
public interface ICurrentUser
{
    Guid? UserId { get; }

    bool IsInstanceAdmin { get; }

    bool IsSystem { get; }

    /// <summary>Set when the caller used an API key limited to one workspace.</summary>
    Guid? KeyWorkspaceId { get; }

    /// <summary>Browser session id when signed in with the session cookie.</summary>
    Guid? SessionId { get; }

    Guid RequireUser();
}
