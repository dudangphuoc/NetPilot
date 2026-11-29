namespace Copilot.Scenarios;

public sealed class IdentityState
{
    public Guid AdminId { get; set; }

    public Guid WorkspaceId { get; set; }

    public string OwnerKey { get; set; } = "";
}
