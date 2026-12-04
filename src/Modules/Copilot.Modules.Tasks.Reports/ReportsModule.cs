using Copilot.Harness;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Reports.Exports;
using Copilot.Modules.Tasks.Reports.Generated;
using Copilot.Modules.Tasks.Reports.Import;
using Copilot.Modules.Tasks.Reports.Layouts;
using Copilot.Modules.Tasks.Reports.Plugin;
using Copilot.Modules.Tasks.Reports.Projects;
using Copilot.Modules.Tasks.Reports.Rendering;
using Copilot.Modules.Tasks.Reports.Summary;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

[assembly: HarnessModule(typeof(Copilot.Modules.Tasks.Reports.ReportsModule), "tasks-reports", ModuleLayer.Products)]

namespace Copilot.Modules.Tasks.Reports;

public sealed class ReportsModule : IHarnessModule
{
    public static void Register(IServiceCollection services, IConfiguration configuration)
    {
        var sandbox = new Uri(configuration["Sandbox:Url"] ?? "http://localhost:8090/");
        services.AddSingleton(_ => new ReportSandbox(new HttpClient { Timeout = TimeSpan.FromMinutes(2) }, sandbox));
        services.AddSingleton(_ => new LayoutExtractClient(new HttpClient { Timeout = TimeSpan.FromMinutes(2) }, sandbox));
        services.AddScoped<LayoutImporter>();
        services.AddSingleton<ReportComposer>();
        services.AddScoped<ITaskExporter, PdfTaskExporter>();
        services.AddScoped<ITaskDocumentExporter, HtmlDocumentExporter>();
        services.AddScoped<ProjectReportData>();
        services.AddSingleton<Copilot.Modules.Tasks.Bot.IBotJobStep, BotSprintReportStep>();
        services.AddSingleton<Copilot.Modules.Tasks.Bot.IBotJobStep, BotWeeklyReportStep>();
        services.AddScoped<Copilot.Modules.Tasks.Projects.IProjectDuplicateStep, LayoutDuplicateStep>();
        services.AddScoped<ProjectReportExporter>();
        services.AddScoped<LayoutScope>();
        services.AddScoped<LayoutData>();
        services.AddScoped<LayoutComposer>();
        services.AddSingleton<LayoutRenderer>();
        services.AddSingleton<StaticSummaryWriter>();
        services.AddScoped<ILayoutSummaryWriter, LlmSummaryWriter>();
        services.AddSingleton<ReportToolRunner>();
        services.AddSingleton(TaskReportTools.Plugin);
        services.AddSingleton<AITool>(sp => TaskReportTools.SectionGet(sp.GetRequiredService<ReportToolRunner>()));
        services.AddSingleton<AITool>(sp => TaskReportTools.SectionUpdate(sp.GetRequiredService<ReportToolRunner>()));
        services.AddSingleton<AITool>(sp => TaskReportTools.Preview(sp.GetRequiredService<ReportToolRunner>()));
        services.AddSingleton<AITool>(sp => TaskReportTools.ExportPdf(sp.GetRequiredService<ReportToolRunner>()));
        services.AddGeneratedHandlers();
    }
}
