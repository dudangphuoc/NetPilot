using Copilot.Modules.Agents.Persistence;

namespace Copilot.Modules.Agents.Environments;

public sealed record EnvironmentsView(List<EnvironmentState> Environments, List<AgentSummaryRow> Agents, List<TemplateChoice> Templates, int? LatestPolicy);
