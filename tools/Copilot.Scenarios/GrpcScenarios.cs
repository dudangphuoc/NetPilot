using Copilot.Contracts.V1;
using Grpc.Core;
using Grpc.Net.Client;
using Grpc.Net.Client.Web;

namespace Copilot.Scenarios;

/// <summary>End-to-end over gRPC-Web against a running copilot-server (browser wire format).</summary>
public static class GrpcScenarios
{
    public static IEnumerable<Scenario> All(string url, string apiKey)
    {
        var channel = GrpcChannel.ForAddress(url, new GrpcChannelOptions { HttpHandler = new GrpcWebHandler(GrpcWebMode.GrpcWebText, new HttpClientHandler()), HttpVersion = new Version(1, 1) });
        var client = new IdentityService.IdentityServiceClient(channel);
        var auth = new Metadata { { "authorization", "Bearer " + apiKey } };
        yield return new("grpc_get_me_with_key", async () => (await client.GetMeAsync(new GetMeRequest(), auth)).Workspaces.Count > 0 ? null : "no workspaces");
        yield return new("grpc_anonymous_unauthenticated", async () => await Status(() => client.GetMeAsync(new GetMeRequest()).ResponseAsync) is (StatusCode.Unauthenticated, "IAM_UNAUTHENTICATED", _) ? null : "not unauthenticated");
        yield return new("grpc_validation_reports_fields", async () =>
        {
            var me = await client.GetMeAsync(new GetMeRequest(), auth);
            var bad = new CreateEmbedKeyRequest { WorkspaceId = me.Workspaces[0].WorkspaceId, Agent = "hello", Name = "x", RatePerMinute = 60 };
            bad.AllowedOrigins.Add("ftp://nope");
            var (code, reason, trailers) = await Status(() => client.CreateEmbedKeyAsync(bad, auth).ResponseAsync);
            return code == StatusCode.InvalidArgument && reason == "VALIDATION_FAILED" && trailers.Get("x-error-field-allowed-origins") is not null ? null : $"{code} {reason}";
        });
        yield return new("grpc_cookie_login_flow", () => CookieFlow(url, client, auth));
        yield return new("grpc_bad_uuid_is_invalid_argument", async () =>
            await Status(() => client.ListEmbedKeysAsync(new ListEmbedKeysRequest { WorkspaceId = "nope" }, auth).ResponseAsync) is (StatusCode.InvalidArgument, _, _) ? null : "not invalid argument");
    }

    private static async Task<string?> CookieFlow(string url, IdentityService.IdentityServiceClient admin, Metadata adminAuth)
    {
        var email = $"cookie-{Guid.CreateVersion7():N}@copilot.local";
        await admin.CreateUserAsync(new CreateUserRequest { Email = email, Name = "Cookie", InitialPassword = "mat-khau-dung-123" }, adminAuth);
        var cookies = new System.Net.CookieContainer();
        var channel = GrpcChannel.ForAddress(url, new GrpcChannelOptions
        {
            HttpHandler = new GrpcWebHandler(GrpcWebMode.GrpcWebText, new HttpClientHandler { CookieContainer = cookies, UseCookies = true }), HttpVersion = new Version(1, 1),
        });
        var auth = new AuthService.AuthServiceClient(channel);
        var identity = new IdentityService.IdentityServiceClient(channel);
        await auth.LoginAsync(new LoginRequest { Email = email, Password = "mat-khau-dung-123" });
        var cookie = cookies.GetCookies(new Uri(url))["copilot_session"];
        var me = await identity.GetMeAsync(new GetMeRequest());
        var foreign = await Status(() => identity.GetMeAsync(new GetMeRequest(), new Metadata { { "origin", "https://evil.example" } }).ResponseAsync);
        var wrong = await Status(() => auth.LoginAsync(new LoginRequest { Email = email, Password = "sai" }).ResponseAsync);
        await auth.LogoutAsync(new LogoutRequest());
        var after = await Status(() => identity.GetMeAsync(new GetMeRequest()).ResponseAsync);
        if (cookie is null || !cookie.HttpOnly) return "cookie missing or not HttpOnly";
        if (me.Email != email) return "GetMe via cookie failed";
        if (foreign.Code != StatusCode.Unauthenticated) return $"cross-origin cookie accepted: {foreign.Code}";
        if (wrong is not (StatusCode.Unauthenticated, "IAM_INVALID_CREDENTIALS", _)) return $"wrong password: {wrong.Code} {wrong.Reason}";
        return after.Code == StatusCode.Unauthenticated ? null : $"after logout: {after.Code}";
    }

    private static async Task<(StatusCode Code, string Reason, Metadata Trailers)> Status(Func<Task> call)
    {
        try { await call(); return (StatusCode.OK, "", []); }
        catch (RpcException e) { return (e.StatusCode, e.Trailers.GetValue("x-error-reason") ?? "", e.Trailers); }
    }
}
