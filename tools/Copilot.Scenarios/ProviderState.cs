namespace Copilot.Scenarios;

/// <summary>Connection ids created by the provider scenarios, in order.</summary>
public sealed class ProviderState
{
    public Guid Instance { get; set; }
    public Guid WorkspaceKey { get; set; }
    public Guid AliceKey { get; set; }
    public Guid BobKey { get; set; }
    public Guid Decision { get; set; }
}
