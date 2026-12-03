using Copilot.Cqrs;
using Copilot.Harness;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Identity.Generated;
using Copilot.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

[assembly: HarnessModule(typeof(Copilot.Modules.Identity.IdentityModule), "identity", ModuleLayer.Kernel)]

namespace Copilot.Modules.Identity;

public sealed class IdentityModule : IHarnessModule
{
    public static void Register(IServiceCollection services, IConfiguration configuration)
    {
        var pepper = configuration["Security:TokenPepper"];
        if (string.IsNullOrEmpty(pepper) || pepper.Length < 32) throw new InvalidOperationException("Security:TokenPepper must be set (32+ chars)");
        services.AddSingleton(new TokenService(System.Text.Encoding.UTF8.GetBytes(pepper)));
        services.AddSingleton(new Sessions.SignupPolicy(configuration["Identity:AllowSignup"] == "true"));
        services.AddScoped<CurrentUser>();
        services.AddScoped<ICurrentUser>(sp => sp.GetRequiredService<CurrentUser>());
        services.AddScoped<WorkspaceAuthorizer>();
        services.AddSingleton<RoleMatrix>();
        services.AddSingleton<OAuth.McpOAuth>();
        var hosts = Workspaces.WorkspaceHosts.From(configuration);
        services.AddSingleton(hosts);
        var mail = Mail.MailOptions.Read(configuration, hosts);
        services.AddSingleton(mail);
        services.AddSingleton<Mail.IMailSender, Mail.SmtpMailSender>();
        if (mail.Enabled) services.AddHostedService<Mail.MailWorker>();
        services.AddSingleton<IRunMiddleware, Profile.ProfileRunMiddleware>();
        services.AddScoped<AfterCommitQueue>();
        services.AddScoped<IAfterCommit>(sp => sp.GetRequiredService<AfterCommitQueue>());
        services.AddScoped<AfterRollbackQueue>();
        services.AddScoped<IAfterRollback>(sp => sp.GetRequiredService<AfterRollbackQueue>());
        services.AddScoped<RequestAuthenticator>();
        services.AddScoped<IRequestBehavior, AccessBehavior>();
        services.AddScoped<IRequestBehavior, AuthorizationBehavior>();
        services.AddScoped<IRequestBehavior, UnitOfWorkBehavior>();
        services.AddGeneratedHandlers();
    }
}
