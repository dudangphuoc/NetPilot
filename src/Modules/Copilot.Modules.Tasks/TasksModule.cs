using Copilot.Harness;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Ai;
using Copilot.Modules.Tasks.Bot;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Generated;
using Copilot.Modules.Tasks.Handover;
using Copilot.Modules.Tasks.Insights;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Journal;
using Copilot.Modules.Tasks.Live;
using Copilot.Modules.Tasks.Plugin;
using Copilot.Modules.Tasks.Projects;
using Copilot.Security;
using Microsoft.Extensions.AI;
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
        services.AddSingleton<TaskEventHub>();
        services.AddSingleton<TaskNotifier>();
        services.AddHostedService<TaskNotifications>();
        services.AddScoped<ProjectAccess>();
        services.AddScoped<ProjectMembers>();
        services.AddScoped<Copilot.Modules.Identity.Sessions.IProjectInviteSignup, ProjectInviteSignup>();
        services.AddScoped<TaskWorkspaces>();
        services.AddScoped<WorkflowEngine>();
        services.AddScoped<ProjectTemplateApplier>();
        services.AddScoped<ProjectInsights>();
        services.AddScoped<ProjectAiChoices>();
        services.AddScoped<ProjectChatClients>();
        services.AddScoped<ItemWriter>();
        services.AddScoped<BotPerson>();
        services.AddScoped<BotRuns>();
        services.AddSingleton<BotRunner>();
        services.AddSingleton<BotJobSteps>();
        services.AddHostedService<BotJobWorker>();
        services.AddScoped<ITaskWorkflowTrigger, WorkflowTrigger>();
        services.AddScoped<TaskDirectory>();
        services.AddScoped<TaskJournal>();
        services.TryAddScoped<ITaskPrSource, EmptyTaskPrSource>();
        services.TryAddScoped<ITaskExporter, EmptyTaskExporter>();
        services.TryAddScoped<ITaskDocumentExporter, EmptyTaskDocumentExporter>();
        services.AddSingleton<TaskToolRunner>();
        services.AddSingleton(TaskTools.Plugin);
        services.AddSingleton<AITool>(sp => TaskTools.List(sp.GetRequiredService<TaskToolRunner>()));
        services.AddSingleton<AITool>(sp => TaskTools.Get(sp.GetRequiredService<TaskToolRunner>()));
        services.AddSingleton<AITool>(sp => TaskTools.Create(sp.GetRequiredService<TaskToolRunner>()));
        services.AddSingleton<AITool>(sp => TaskTools.Update(sp.GetRequiredService<TaskToolRunner>()));
        services.AddSingleton<AITool>(sp => TaskTools.SetField(sp.GetRequiredService<TaskToolRunner>()));
        services.AddSingleton<AITool>(sp => TaskTools.Comment(sp.GetRequiredService<TaskToolRunner>()));
        services.AddSingleton<AITool>(sp => TaskTools.WorklogAdd(sp.GetRequiredService<TaskToolRunner>(), sp.GetRequiredService<IClock>()));
        services.AddSingleton<AITool>(sp => TaskTools.Fields(sp.GetRequiredService<TaskToolRunner>()));
        services.AddSingleton<AITool>(sp => TaskTools.Insights(sp.GetRequiredService<TaskToolRunner>()));
        services.AddTaskHandover();
        services.AddGeneratedHandlers();
    }
}
