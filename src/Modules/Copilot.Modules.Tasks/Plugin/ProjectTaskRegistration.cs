using Copilot.Security;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Modules.Tasks.Plugin;

public static class ProjectTaskRegistration
{
    public static IServiceCollection AddProjectTaskTools(this IServiceCollection services)
    {
        services.AddSingleton<TaskToolRunner>();
        services.AddSingleton(ProjectTaskTools.Plugin);
        services.AddSingleton<AITool>(sp => ProjectTaskTools.ListProjects(sp.GetRequiredService<TaskToolRunner>()));
        services.AddSingleton<AITool>(sp => ProjectTaskTools.ListTasks(sp.GetRequiredService<TaskToolRunner>()));
        services.AddSingleton<AITool>(sp => ProjectTaskTools.GetTask(sp.GetRequiredService<TaskToolRunner>()));
        services.AddSingleton<AITool>(sp => ProjectTaskTools.CreateTask(sp.GetRequiredService<TaskToolRunner>()));
        services.AddSingleton<AITool>(sp => ProjectTaskTools.UpdateTask(sp.GetRequiredService<TaskToolRunner>()));
        services.AddSingleton<AITool>(sp => ProjectTaskTools.AddComment(sp.GetRequiredService<TaskToolRunner>()));
        services.AddSingleton<AITool>(sp => ProjectTaskTools.LogTime(sp.GetRequiredService<TaskToolRunner>(), sp.GetRequiredService<IClock>()));
        return services.AddSingleton<AITool>(sp => ProjectTaskTools.DeleteTasks(sp.GetRequiredService<TaskToolRunner>()));
    }
}
