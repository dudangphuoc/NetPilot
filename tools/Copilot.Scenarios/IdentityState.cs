namespace Copilot.Scenarios;

/// <summary>Shared state of the identity scenarios, filled by the bootstrap scenario.</summary>
public sealed class IdentityState
{
    public Guid AdminId { get; set; }

    public Guid WorkspaceId { get; set; }

    public string OwnerKey { get; set; } = "";
}
