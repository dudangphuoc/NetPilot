using Copilot.Modules.Tasks.Extensibility;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Copilot.Modules.Tasks.Ai;

public static class AiRegistration
{
    public static IServiceCollection AddProjectAi(this IServiceCollection services)
    {
        services.TryAddScoped<IntegrationsAdmin>();
        return services.AddScoped<ProjectAiChoices>().AddScoped<ProjectChatClients>();
    }
}
