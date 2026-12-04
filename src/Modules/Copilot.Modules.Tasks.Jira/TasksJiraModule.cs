using Copilot.Harness;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Jira.Client;
using Copilot.Modules.Tasks.Jira.Global;
using Copilot.Modules.Tasks.Jira.Generated;
using Copilot.Modules.Tasks.Jira.Sync;
using Copilot.Modules.Tasks.Plugin;
using Copilot.Security;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

[assembly: HarnessModule(typeof(Copilot.Modules.Tasks.Jira.TasksJiraModule), "tasks-jira", ModuleLayer.Products)]

namespace Copilot.Modules.Tasks.Jira;

public sealed class TasksJiraModule : IHarnessModule
{
    public static void Register(IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(_ => SecretBox.Parse(configuration["Security:SecretKeys"]));
        services.AddSingleton(new JiraOptions(
            bool.TryParse(configuration["TasksJira:AllowAnyHost"], out var any) && any,
            int.TryParse(configuration["TasksJira:MaxIssuesPerRun"], out var max) && max > 0 ? max : 2000,
            TimeSpan.FromMinutes(int.TryParse(configuration["TasksJira:RunTimeoutMinutes"], out var minutes) && minutes > 0 ? minutes : 20),
            int.TryParse(configuration["TasksJira:MinIntervalMinutes"], out var interval) && interval > 0 ? interval : 5));
        services.AddSingleton<JiraClientFactory>();
        services.AddSingleton<JiraTransactions>();
        services.AddSingleton<JiraRunner>();
        services.AddScoped<JiraFieldMap>();
        services.AddScoped<JiraIssueSync>();
        services.AddScoped<JiraLinker>();
        services.AddScoped<JiraJournalSync>();
        services.AddScoped<JiraIssueContent>();
        services.AddSingleton<JiraAttachmentFetch>();
        services.AddSingleton<JiraJournalPush>();
        services.AddSingleton<JiraCommentPush>();
        services.AddSingleton<Copilot.Modules.Tasks.Sync.IProjectSyncSource, JiraProjectSyncSource>();
        services.AddScoped<ITaskSyncTarget, JiraSyncTarget>();
        services.AddScoped<Copilot.Modules.Tasks.Projects.IProjectDuplicateStep, JiraDuplicateStep>();
        services.AddSingleton<JiraPusher>();
        services.AddSingleton<JiraInbox>();
        services.AddSingleton<JiraManualImport>();
        services.AddSingleton<JiraManualPull>();
        services.AddSingleton<JiraKeyPull>();
        services.AddSingleton<JiraStatusPush>();
        services.TryAddScoped<IntegrationsAdmin>();
        services.AddSingleton<JiraIntegrationsMigrator>();
        services.AddHostedService(sp => sp.GetRequiredService<JiraIntegrationsMigrator>());
        services.AddHostedService<JiraWorker>();
        services.AddSingleton<AITool>(sp => PullJiraIssueTool.Create(sp.GetRequiredService<TaskToolRunner>()));
        services.AddGeneratedHandlers();
    }
}
