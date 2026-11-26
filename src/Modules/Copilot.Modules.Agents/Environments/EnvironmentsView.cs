using Copilot.Modules.Agents.Persistence;

namespace Copilot.Modules.Agents.Environments;

/// <summary>dev and prod of a workspace plus what can be pinned (agents, templates, policy), S-06.</summary>
public sealed record EnvironmentsView(List<EnvironmentState> Environments, List<AgentSummaryRow> Agents, List<TemplateChoice> Templates, int? LatestPolicy);
