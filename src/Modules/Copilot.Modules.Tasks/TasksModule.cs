using Copilot.Harness;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Ai;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Generated;
using Copilot.Modules.Tasks.Insights;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Journal;
using Copilot.Modules.Tasks.Projects;
using Copilot.Modules.Tasks.Templates;
using Copilot.Modules.Tasks.Workflows;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

[assembly: HarnessModule(typeof(Copilot.Modules.Tasks.TasksModule), "tasks", ModuleLayer.Products)]

namespace Copilot.Modules.Tasks;

public sealed class TasksModule : IHarnessModule
{
    public static void Register(IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<ProjectAccess>();
        services.AddScoped<ProjectMembers>();
        services.AddScoped<TaskWorkspaces>();
        services.AddScoped<WorkflowEngine>();
        services.AddScoped<ProjectTemplateApplier>();
        services.AddScoped<ProjectInsights>();
        services.AddScoped<ProjectAiChoices>();
        services.AddScoped<ProjectChatClients>();
        services.AddScoped<ItemWriter>();
        services.AddScoped<ITaskWorkflowTrigger, WorkflowTrigger>();
        services.AddScoped<TaskDirectory>();
        services.AddScoped<TaskJournal>();
        services.TryAddScoped<ITaskPrSource, EmptyTaskPrSource>();
        services.TryAddScoped<ITaskExporter, EmptyTaskExporter>();
        services.TryAddScoped<ITaskDocumentExporter, EmptyTaskDocumentExporter>();
        services.AddGeneratedHandlers();
    }
}
