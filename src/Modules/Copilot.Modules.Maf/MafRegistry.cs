using Copilot.Maf.Sdk;

namespace Copilot.Modules.Maf;

/// <summary>Registered MAF agents; "key" picks the highest version, "key@n" a fixed one.</summary>
public sealed class MafRegistry(IEnumerable<MafAgentRegistration> registrations)
{
    private readonly MafAgentRegistration[] _all = [.. registrations];

    public MafAgentRegistration? Find(string agentRef)
    {
        var at = agentRef.IndexOf('@');
        var key = at < 0 ? agentRef : agentRef[..at];
        int? version = at < 0 ? null : int.TryParse(agentRef[(at + 1)..], out var v) ? v : -1;
        return _all.Where(r => r.Key == key && (version is null || r.Version == version)).MaxBy(r => r.Version);
    }
}
