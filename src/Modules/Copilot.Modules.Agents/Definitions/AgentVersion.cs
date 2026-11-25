using Copilot.Modules.Agents.Persistence;

namespace Copilot.Modules.Agents.Definitions;

/// <summary>An agent version with its spec parsed.</summary>
public sealed record AgentVersion(AgentRow Row, AgentSpec Spec);
