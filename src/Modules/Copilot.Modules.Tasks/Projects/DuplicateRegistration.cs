using Copilot.Modules.Tasks.Templates;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Modules.Tasks.Projects;

public static class DuplicateRegistration
{
    public static IServiceCollection AddProjectDuplicates(this IServiceCollection services) =>
        services.AddScoped<ProjectTemplateApplier>().AddScoped<DuplicateProjects>();
}
