using Microsoft.Agents.AI;

namespace Copilot.Maf.Sdk;

/// <summary>A MAF agent known to Copilot: key, version, name, tool patterns ("ticket_*"), factory; Remote = served by
/// the MAF runner (C-30).</summary>
public sealed record MafAgentRegistration(string Key, int Version, string Name, IReadOnlyList<string> Tools, Func<MafAgentContext, AIAgent> Create,
    bool Remote = false);
