using Copilot.Modules.Tasks.Reports.Rendering;

namespace Copilot.Modules.Tasks.Reports.Projects;

public static class ProjectReportKinds
{
    public const string Sprint = "sprint";
    public const string Roadmap = "roadmap";
    public const string Insights = "insights";

    public static string Require(string? kind) => (kind ?? "").Trim() switch
    {
        Sprint => Sprint,
        Roadmap => Roadmap,
        Insights => Insights,
        _ => throw TemplateRules.Invalid("kind", "One of sprint, roadmap, insights"),
    };
}
