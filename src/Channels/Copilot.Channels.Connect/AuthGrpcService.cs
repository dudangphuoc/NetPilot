using Copilot.Contracts.V1;
using Copilot.Cqrs;
using Copilot.Modules.Identity.Email;
using Copilot.Modules.Identity.Mail;
using Copilot.Modules.Identity.Sessions;
using Copilot.Modules.Identity.Workspaces;
using Microsoft.Extensions.DependencyInjection;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using Microsoft.AspNetCore.Http;

namespace Copilot.Channels.Connect;

public sealed class AuthGrpcService(IMediator mediator, SignupPolicy signup, MailOptions mail) : AuthService.AuthServiceBase
{
    public override async Task<LoginResponse> Login(LoginRequest request, ServerCallContext context)
    {
        var http = context.GetHttpContext();
        var outcome = await mediator.Send(new LoginCommand(request.Email, request.Password, http.Request.Headers.UserAgent.ToString()), context.CancellationToken);
        if (!outcome.Ok)
            throw new RpcException(new Status(StatusCode.Unauthenticated, FailureMessage(outcome.FailureReason)),
                new Metadata { { "x-error-reason", outcome.FailureReason ?? "IAM_INVALID_CREDENTIALS" } });
        if (Cookie(http, null).Domain is not null) http.Response.Cookies.Delete(SessionPolicy.CookieName, HostOnly(http));
        http.Response.Cookies.Append(SessionPolicy.CookieName, outcome.Token!, Cookie(http, outcome.ExpiresAt));
        return new LoginResponse { UserId = outcome.UserId!.Value.ToString(), ExpiresAt = Timestamp.FromDateTimeOffset(outcome.ExpiresAt!.Value) };
    }

    public override async Task<RegisterResponse> Register(RegisterRequest request, ServerCallContext context)
    {
        var created = await mediator.Send(new RegisterCommand(request.Email, request.Name, request.Password, request.InviteCode.Length > 0 ? request.InviteCode : null,
            request.ProjectInviteToken.Length > 0 ? request.ProjectInviteToken : null), context.CancellationToken);
        var response = new RegisterResponse
        {
            UserId = created.UserId.ToString(), WorkspaceId = created.PendingApproval ? "" : created.WorkspaceId.ToString(),
            VerificationRequired = created.VerificationRequired, PendingApproval = created.PendingApproval,
        };
        if (!created.VerificationRequired && !created.PendingApproval) response.ExpiresAt = (await Login(new LoginRequest { Email = request.Email, Password = request.Password }, context)).ExpiresAt;
        return response;
    }

    private static string FailureMessage(string? reason) => reason switch
    {
        "IAM_ACCOUNT_LOCKED" => "Account temporarily locked",
        "IAM_EMAIL_UNVERIFIED" => "Email not verified yet: open the link we mailed you",
        _ => "Incorrect email or password",
    };

    public override Task<GetAuthConfigResponse> GetAuthConfig(GetAuthConfigRequest request, ServerCallContext context) =>
        Task.FromResult(new GetAuthConfigResponse { SignupEnabled = signup.Enabled, MailEnabled = mail.Enabled });

    public override async Task<LogoutResponse> Logout(LogoutRequest request, ServerCallContext context)
    {
        await mediator.Send(new LogoutCommand(), context.CancellationToken);
        var http = context.GetHttpContext();
        http.Response.Cookies.Delete(SessionPolicy.CookieName, Cookie(http, null));
        http.Response.Cookies.Delete(SessionPolicy.CookieName, HostOnly(http));
        return new LogoutResponse();
    }

    public override async Task<ChangePasswordResponse> ChangePassword(ChangePasswordRequest request, ServerCallContext context) =>
        new() { OtherSessionsSignedOut = await mediator.Send(new ChangePasswordCommand(request.CurrentPassword, request.NewPassword), context.CancellationToken) };

    public override async Task<SetUserPasswordResponse> SetUserPassword(SetUserPasswordRequest request, ServerCallContext context) =>
        new() { UserId = (await mediator.Send(new SetUserPasswordCommand(request.Email, request.Password), context.CancellationToken)).ToString() };

    private static CookieOptions HostOnly(HttpContext http) => new() { HttpOnly = true, Secure = http.Request.IsHttps, SameSite = SameSiteMode.Strict, Path = "/" };

    private static CookieOptions Cookie(HttpContext http, DateTimeOffset? expires)
    {
        var baseDomain = http.RequestServices.GetRequiredService<WorkspaceHosts>().BaseDomain;
        var host = http.Request.Host.Host.ToLowerInvariant();
        var shared = baseDomain.Length > 0 && (host == baseDomain || host.EndsWith("." + baseDomain, StringComparison.Ordinal));
        return new() { HttpOnly = true, Secure = http.Request.IsHttps, SameSite = SameSiteMode.Strict, Path = "/", Expires = expires, Domain = shared ? baseDomain : null };
    }

    public override async Task<RequestPasswordResetResponse> RequestPasswordReset(RequestPasswordResetRequest request, ServerCallContext context)
    {
        await mediator.Send(new RequestPasswordResetCommand(request.Email), context.CancellationToken);
        return new RequestPasswordResetResponse();
    }

    public override async Task<ResetPasswordResponse> ResetPassword(ResetPasswordRequest request, ServerCallContext context) =>
        new() { SessionsSignedOut = await mediator.Send(new ResetPasswordCommand(request.Token, request.NewPassword), context.CancellationToken) };

    public override async Task<VerifyEmailResponse> VerifyEmail(VerifyEmailRequest request, ServerCallContext context)
    {
        await mediator.Send(new VerifyEmailCommand(request.Token), context.CancellationToken);
        return new VerifyEmailResponse();
    }

    public override async Task<ResendVerificationResponse> ResendVerification(ResendVerificationRequest request, ServerCallContext context)
    {
        await mediator.Send(new ResendVerificationCommand(request.Email), context.CancellationToken);
        return new ResendVerificationResponse();
    }

    public override async Task<GetProjectInviteResponse> GetProjectInvite(GetProjectInviteRequest request, ServerCallContext context)
    {
        var i = await mediator.Query(new Copilot.Modules.Tasks.Access.GetProjectInvitePreviewQuery(request.Token), context.CancellationToken);
        return new GetProjectInviteResponse
        {
            ProjectName = i.ProjectName, ProjectKey = i.ProjectKey, Name = i.Name, Email = i.Email, Role = i.Role, ExpiresAt = Timestamp.FromDateTimeOffset(i.ExpiresAt),
        };
    }

    public override async Task<GetInviteResponse> GetInvite(GetInviteRequest request, ServerCallContext context)
    {
        var i = await mediator.Query(new Copilot.Modules.Identity.Invites.GetInviteQuery(request.Code), context.CancellationToken);
        return new GetInviteResponse { WorkspaceId = i.WorkspaceId.ToString(), WorkspaceName = i.WorkspaceName, WorkspaceSlug = i.WorkspaceSlug, Role = i.Role };
    }
}
