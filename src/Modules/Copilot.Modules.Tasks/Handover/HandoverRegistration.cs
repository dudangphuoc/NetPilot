using Copilot.Modules.Identity.Users;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Modules.Tasks.Handover;

public static class HandoverRegistration
{
    public static IServiceCollection AddTaskHandover(this IServiceCollection services)
    {
        services.AddScoped<HandoverWork>();
        services.AddScoped<IUserOffboardStep, TasksOffboardStep>();
        return services;
    }
}
