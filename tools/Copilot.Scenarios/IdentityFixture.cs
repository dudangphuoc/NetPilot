using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Identity.Keys;
using Copilot.Modules.Identity.Persistence;
using Copilot.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Scenarios;

/// <summary>Identity module over a scratch database; each call runs in its own scope as a given principal. With mail
/// on (C-46) mails stay in iam.mail_outbox (the worker is not started) and sign-in needs a verified address.</summary>
public sealed class IdentityFixture(ScratchDatabase db, bool mail = false) : IAsyncDisposable
{
    private readonly ServiceProvider _services = Build(db.Connection, mail);

    public async Task<T> AsSystem<T>(Func<IMediator, Task<T>> body) => await Run(u => u.AsSystem(), body);

    public async Task<T> AsBearer<T>(string? bearer, Func<IMediator, Task<T>> body)
    {
        await using var scope = _services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<RequestAuthenticator>().AuthenticateAsync(new RequestCredentials(bearer, null, true), default);
        return await body(scope.ServiceProvider.GetRequiredService<IMediator>());
    }

    public async Task<bool> Authenticates(string bearer)
    {
        await using var scope = _services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<RequestAuthenticator>().AuthenticateAsync(new RequestCredentials(bearer, null, true), default);
    }

    public async Task<string> IssueKeyAsync(string email)
    {
        await using var scope = _services.CreateAsyncScope();
        var write = scope.ServiceProvider.GetRequiredService<IWriteSession>();
        var userId = await write.FindUserByEmailAsync(email, default) ?? throw new InvalidOperationException(email);
        var token = TokenService.New("cpk_");
        var hash = scope.ServiceProvider.GetRequiredService<TokenService>().Hash(token);
        await write.InsertApiKeyAsync(Ids.New(), userId, null, "scenario", hash, IdentityRules.Hint(token), scope.ServiceProvider.GetRequiredService<IClock>().UtcNow, default);
        return token;
    }

    public async Task<T> AsSession<T>(string? cookie, bool sameOrigin, Func<IMediator, ICurrentUser, Task<T>> body)
    {
        await using var scope = _services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<RequestAuthenticator>().AuthenticateAsync(new RequestCredentials(null, cookie, sameOrigin), default);
        return await body(scope.ServiceProvider.GetRequiredService<IMediator>(), scope.ServiceProvider.GetRequiredService<ICurrentUser>());
    }

    public async Task<T> Anonymous<T>(Func<IMediator, Task<T>> body)
    {
        await using var scope = _services.CreateAsyncScope();
        return await body(scope.ServiceProvider.GetRequiredService<IMediator>());
    }

    private async Task<T> Run<T>(Action<CurrentUser> who, Func<IMediator, Task<T>> body)
    {
        await using var scope = _services.CreateAsyncScope();
        who(scope.ServiceProvider.GetRequiredService<CurrentUser>());
        return await body(scope.ServiceProvider.GetRequiredService<IMediator>());
    }

    private static ServiceProvider Build(string connection, bool mail)
    {
        List<KeyValuePair<string, string?>> settings = [new("Security:TokenPepper", "scenario-pepper-0123456789-0123456789"), new("Identity:AllowSignup", "true")];
        if (mail) settings.AddRange([new("Mail:Smtp:Host", "smtp.scenario.invalid"), new("Mail:PublicUrl", "https://copilot.scenario.test"), new("Identity:RequireEmailVerification", "true")]);
        var config = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IClock, SystemClock>();
        services.AddCopilotData(connection);
        IdentityModule.Register(services, config);
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }

    public ValueTask DisposeAsync() => _services.DisposeAsync();
}
