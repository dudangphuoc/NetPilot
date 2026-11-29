using Copilot.Modules.Agents.Persistence;

namespace Copilot.Modules.Agents.Definitions;

public sealed record AgentVersion(AgentRow Row, AgentSpec Spec);
