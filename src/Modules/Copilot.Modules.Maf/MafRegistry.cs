using Copilot.Maf.Sdk;

namespace Copilot.Modules.Maf;

/// <summary>Registered MAF agents (in-process ones from DI, runner ones added at run time); "key" picks the highest
/// version, "key@n" a fixed one.</summary>
public sealed class MafRegistry(IEnumerable<MafAgentRegistration> registrations)
{
    private readonly Lock _gate = new();
    private MafAgentRegistration[] _all = [.. registrations];

    public IReadOnlyList<MafAgentRegistration> All => Volatile.Read(ref _all);

    public MafAgentRegistration? Find(string agentRef)
    {
        var at = agentRef.IndexOf('@');
        var key = at < 0 ? agentRef : agentRef[..at];
        int? version = at < 0 ? null : int.TryParse(agentRef[(at + 1)..], out var v) ? v : -1;
        return Volatile.Read(ref _all).Where(r => r.Key == key && (version is null || r.Version == version)).MaxBy(r => r.Version);
    }

    /// <summary>Adds an agent unless that key and version is already known (in-process registrations win).</summary>
    public bool TryAdd(MafAgentRegistration registration)
    {
        lock (_gate)
        {
            if (_all.Any(r => r.Key == registration.Key && r.Version == registration.Version)) return false;
            Volatile.Write(ref _all, [.. _all, registration]);
            return true;
        }
    }
}
