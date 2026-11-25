using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Identity.Workspaces;
using Copilot.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Cli;

/// <summary>copilot admin bootstrap: first instance admin + workspace + API key, run as the system principal.</summary>
public static class AdminCommands
{
    public static async Task<int> BootstrapAsync(CliOptions o)
    {
        await using var services = Services(o);
        await using var scope = services.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<CurrentUser>().AsSystem();
        var slug = o.Require("workspace");
        var command = new BootstrapInstanceCommand(o.Require("email"), o.Require("name"), slug, o.Get("workspace-name") ?? slug,
            Environment.GetEnvironmentVariable("COPILOT_ADMIN_PASSWORD") is { Length: > 0 } pw ? pw : null);
        var result = await scope.ServiceProvider.GetRequiredService<IMediator>().Send(command);
        Console.WriteLine($"user       {result.UserId}");
        Console.WriteLine($"workspace  {result.WorkspaceId} ({slug})");
        Console.WriteLine($"api key    {result.ApiKey}   (shown once)");
        return 0;
    }

    public static ServiceProvider Services(CliOptions o)
    {
        var pepper = o.Get("pepper") ?? Environment.GetEnvironmentVariable("COPILOT_TOKEN_PEPPER") ?? "";
        var config = new ConfigurationBuilder().AddInMemoryCollection([new("Security:TokenPepper", pepper)]).Build();
        var services = new ServiceCollection();
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IClock, SystemClock>();
        services.AddCopilotData(o.Connection);
        IdentityModule.Register(services, config);
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }
}
