using Copilot.Harness;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.GitHub.Api;
using Copilot.Modules.Tasks.GitHub.App;
using Copilot.Modules.Tasks.GitHub.Generated;
using Copilot.Modules.Tasks.GitHub.Global;
using Copilot.Modules.Tasks.GitHub.Linking;
using Copilot.Modules.Tasks.GitHub.Login;
using Copilot.Modules.Tasks.GitHub.Prs;
using Copilot.Modules.Tasks.GitHub.Settings;
using Copilot.Modules.Tasks.GitHub.Sync;
using Copilot.Modules.Tasks.GitHub.Tools;
using Copilot.Modules.Tasks.GitHub.Webhooks;
using Copilot.Security;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

[assembly: HarnessModule(typeof(Copilot.Modules.Tasks.GitHub.TasksGitHubModule), "tasks-github", ModuleLayer.Products)]

namespace Copilot.Modules.Tasks.GitHub;

public sealed class TasksGitHubModule : IHarnessModule
{
    public static void Register(IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(_ => SecretBox.Parse(configuration["Security:SecretKeys"]));
        services.AddSingleton(GitHubAppOptions.From(configuration));
        services.AddSingleton<GitHubHttp>();
        services.AddSingleton<GitHubClient>();
        services.AddSingleton<GitHubDeviceFlow>();
        services.AddSingleton<AppSecretStore>();
        services.AddSingleton<GitHubAppAuth>();
        services.AddScoped<UserTokens>();
        services.AddSingleton<WorkspaceSettingsStore>();
        services.AddScoped<GitHubAccess>();
        services.AddScoped<PrTimeline>();
        services.AddScoped<PrWorkflow>();
        services.AddScoped<PrStore>();
        services.AddScoped<ReviewStore>();
        services.AddScoped<RepoSync>();
        services.AddScoped<DeliveryHandlers>();
        services.AddScoped<ITaskPrSource, GitHubPrSource>();
        services.AddScoped<Copilot.Modules.Identity.Users.IUserOffboardStep, Offboard.GitHubOffboardStep>();
        services.AddScoped<Copilot.Modules.Tasks.Projects.IProjectDuplicateStep, GitHubDuplicateStep>();
        services.AddSingleton<GitHubWorkerSteps>();
        services.AddSingleton<Copilot.Modules.Tasks.Sync.IProjectSyncSource, ProjectSyncRequestGitHub>();
        services.TryAddScoped<IntegrationsAdmin>();
        services.AddSingleton<GitHubIntegrationsMigrator>();
        services.AddHostedService(sp => sp.GetRequiredService<GitHubIntegrationsMigrator>());
        services.AddHostedService<GitHubWorker>();
        services.AddSingleton<PrToolScope>();
        services.AddSingleton(PrTools.Plugin);
        services.AddSingleton<AITool>(sp => LinkPrTool.Create(sp.GetRequiredService<Copilot.Modules.Tasks.Plugin.TaskToolRunner>()));
        for (var i = 0; i < PrTools.Count; i++)
        {
            var index = i;
            services.AddSingleton<AITool>(sp => PrTools.Create(sp.GetRequiredService<PrToolScope>())[index]);
        }
        services.AddGeneratedHandlers();
    }
}
