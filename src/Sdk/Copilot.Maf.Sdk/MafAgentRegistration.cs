using Microsoft.Agents.AI;

namespace Copilot.Maf.Sdk;

public sealed record MafAgentRegistration(string Key, int Version, string Name, IReadOnlyList<string> Tools, Func<MafAgentContext, AIAgent> Create,
    bool Remote = false);
