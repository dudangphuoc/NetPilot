using Copilot.Cqrs;
using Copilot.Modules.Tasks.GitHub.App;
using Copilot.Modules.Tasks.GitHub.Login;
using Copilot.Modules.Tasks.GitHub.Merge;
using Copilot.Modules.Tasks.GitHub.Persistence;
using Copilot.Modules.Tasks.GitHub.Prs;
using Copilot.Modules.Tasks.GitHub.Repos;
using Copilot.Modules.Tasks.GitHub.Reviews;
using Copilot.Modules.Tasks.GitHub.Settings;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using V1 = Copilot.Contracts.V1;

namespace Copilot.Channels.Connect;

public sealed class TasksGitHubGrpcService(IMediator mediator) : V1.TasksGitHubService.TasksGitHubServiceBase
{
    public const string WebClient = "web";

    public override async Task<V1.GetTaskGitHubProjectAppResponse> GetTaskGitHubProjectApp(V1.GetTaskGitHubProjectAppRequest r, ServerCallContext context) =>
        new() { App = ToProto(await mediator.Query(new GetTaskGitHubProjectAppQuery(Ws(r.WorkspaceId)), context.CancellationToken)) };

    public override async Task<V1.SaveTaskGitHubProjectAppResponse> SaveTaskGitHubProjectApp(V1.SaveTaskGitHubProjectAppRequest r, ServerCallContext context) =>
        new()
        {
            App = ToProto(await mediator.Send(new SaveTaskGitHubProjectAppCommand(Ws(r.WorkspaceId), r.AppId, r.ClientId, r.PrivateKeyPem, r.WebhookSecret,
                r.ClientSecret), context.CancellationToken)),
        };

    public override async Task<V1.GetTaskGitHubSettingsResponse> GetTaskGitHubSettings(V1.GetTaskGitHubSettingsRequest r, ServerCallContext context) =>
        new() { Settings = ToProto(await mediator.Query(new GetTaskGitHubSettingsQuery(Ws(r.WorkspaceId)), context.CancellationToken)) };

    public override async Task<V1.SaveTaskGitHubSettingsResponse> SaveTaskGitHubSettings(V1.SaveTaskGitHubSettingsRequest r, ServerCallContext context) =>
        new()
        {
            Settings = ToProto(await mediator.Send(new SaveTaskGitHubSettingsCommand(Ws(r.WorkspaceId), r.Mode, r.Token, r.WebhookSecret),
                context.CancellationToken)),
        };

    public override async Task<V1.TestTaskGitHubConnectionResponse> TestTaskGitHubConnection(V1.TestTaskGitHubConnectionRequest r, ServerCallContext context)
    {
        var t = await mediator.Query(new TestTaskGitHubConnectionQuery(Ws(r.WorkspaceId)), context.CancellationToken);
        var response = new V1.TestTaskGitHubConnectionResponse { Ok = t.Ok, Mode = t.Mode, Account = t.Account };
        response.Problems.AddRange(t.Problems);
        return response;
    }

    public override async Task<V1.StartTaskGitHubLoginResponse> StartTaskGitHubLogin(V1.StartTaskGitHubLoginRequest r, ServerCallContext context)
    {
        var s = await mediator.Send(new StartTaskGitHubLoginCommand(Ws(r.WorkspaceId)), context.CancellationToken);
        return new()
        {
            LoginId = s.LoginId.ToString(), UserCode = s.UserCode, VerificationUri = s.VerificationUri, IntervalSeconds = s.IntervalSeconds,
            ExpiresAt = Timestamp.FromDateTimeOffset(s.ExpiresAt),
        };
    }

    public override async Task<V1.PollTaskGitHubLoginResponse> PollTaskGitHubLogin(V1.PollTaskGitHubLoginRequest r, ServerCallContext context)
    {
        var p = await mediator.Send(new PollTaskGitHubLoginCommand(ProtoIds.Parse(r.LoginId, "login_id")), context.CancellationToken);
        return new() { Status = p.Status, Login = p.Login };
    }

    public override async Task<V1.ListTaskGitHubReposResponse> ListTaskGitHubRepos(V1.ListTaskGitHubReposRequest r, ServerCallContext context)
    {
        var rows = await mediator.Query(new ListTaskGitHubReposQuery(Ws(r.WorkspaceId)), context.CancellationToken);
        var response = new V1.ListTaskGitHubReposResponse();
        response.Repos.AddRange(rows.Select(ToProto));
        return response;
    }

    public override async Task<V1.ListTaskGitHubInstallationsResponse> ListTaskGitHubInstallations(V1.ListTaskGitHubInstallationsRequest r,
        ServerCallContext context)
    {
        var rows = await mediator.Query(new ListTaskGitHubInstallationsQuery(Ws(r.WorkspaceId)), context.CancellationToken);
        var response = new V1.ListTaskGitHubInstallationsResponse();
        response.Installations.AddRange(rows.Select(i => new V1.TaskGitHubInstallation { Id = i.Id, Account = i.Account }));
        return response;
    }

    public override async Task<V1.SaveTaskGitHubRepoResponse> SaveTaskGitHubRepo(V1.SaveTaskGitHubRepoRequest r, ServerCallContext context) =>
        new() { Repo = ToProto(await mediator.Send(new SaveTaskGitHubRepoCommand(Ws(r.WorkspaceId), r.InstallationId, r.Owner, r.Name), context.CancellationToken)) };

    public override async Task<V1.ListTaskPrsResponse> ListTaskPrs(V1.ListTaskPrsRequest r, ServerCallContext context)
    {
        var response = new V1.ListTaskPrsResponse();
        var rows = ProtoIds.ParseOptional(r.ItemId, "item_id") is { } itemId
            ? await mediator.Query(new ListTaskPrsQuery(Ws(r.WorkspaceId), itemId), context.CancellationToken)
            : await mediator.Query(new ListWorkspaceTaskPrsQuery(Ws(r.WorkspaceId), r.State, r.Limit), context.CancellationToken);
        response.Prs.AddRange(rows.Select(ToProto));
        return response;
    }

    public override async Task<V1.LinkTaskPrResponse> LinkTaskPr(V1.LinkTaskPrRequest r, ServerCallContext context)
    {
        var rows = await mediator.Send(new LinkTaskPrCommand(Ws(r.WorkspaceId), ProtoIds.Parse(r.ItemId, "item_id"), ProtoIds.Parse(r.RepoId, "repo_id"), r.Number),
            context.CancellationToken);
        var response = new V1.LinkTaskPrResponse();
        response.Prs.AddRange(rows.Select(ToProto));
        return response;
    }

    public override async Task<V1.UnlinkTaskPrResponse> UnlinkTaskPr(V1.UnlinkTaskPrRequest r, ServerCallContext context)
    {
        var rows = await mediator.Send(new UnlinkTaskPrCommand(Ws(r.WorkspaceId), ProtoIds.Parse(r.ItemId, "item_id"), ProtoIds.Parse(r.PrId, "pr_id")),
            context.CancellationToken);
        var response = new V1.UnlinkTaskPrResponse();
        response.Prs.AddRange(rows.Select(ToProto));
        return response;
    }

    public override async Task<V1.ListTaskPrReviewsResponse> ListTaskPrReviews(V1.ListTaskPrReviewsRequest r, ServerCallContext context)
    {
        var rows = await mediator.Query(new ListTaskPrReviewsQuery(Ws(r.WorkspaceId), ProtoIds.Parse(r.PrId, "pr_id")), context.CancellationToken);
        var response = new V1.ListTaskPrReviewsResponse();
        response.Reviews.AddRange(rows.Select(ToProto));
        return response;
    }

    public override async Task<V1.SubmitTaskPrReviewResponse> SubmitTaskPrReview(V1.SubmitTaskPrReviewRequest r, ServerCallContext context) =>
        new()
        {
            Review = ToProto(await mediator.Send(new SubmitTaskPrReviewCommand(Ws(r.WorkspaceId), ProtoIds.Parse(r.PrId, "pr_id"), r.Verdict, r.Body,
                r.FindingsJson, r.PostToGithub, WebClient), context.CancellationToken)),
        };

    public override async Task<V1.MergeTaskPrResponse> MergeTaskPr(V1.MergeTaskPrRequest r, ServerCallContext context)
    {
        var m = await mediator.Send(new MergeTaskPrCommand(Ws(r.WorkspaceId), ProtoIds.Parse(r.PrId, "pr_id"), r.Method, r.ExpectedHeadSha),
            context.CancellationToken);
        return new() { PrId = m.PrId.ToString(), Method = m.Method, MergeSha = m.MergeSha, MergedBy = m.MergedBy, MergedAt = Timestamp.FromDateTimeOffset(m.MergedAt) };
    }

    private static Guid Ws(string value) => ProtoIds.Parse(value, "workspace_id");

    private static V1.TaskGitHubRepo ToProto(RepoRow r)
    {
        var repo = new V1.TaskGitHubRepo
        {
            Id = r.Id.ToString(), InstallationId = r.InstallationId ?? 0, Owner = r.Owner, Name = r.Name, NextSyncAt = Timestamp.FromDateTimeOffset(r.NextSyncAt),
            LastStatus = r.LastStatus ?? "", LastError = r.LastError ?? "", LastSyncedAt = r.LastSyncedAt is { } at ? Timestamp.FromDateTimeOffset(at) : null,
        };
        repo.AllowedMethods.AddRange(r.AllowedMethods);
        return repo;
    }

    private static V1.TaskGitHubProjectApp ToProto(TaskGitHubProjectApp a) => new()
    {
        Configured = a.Configured, AppId = a.AppId, ClientId = a.ClientId, PrivateKeySaved = a.PrivateKeySaved, WebhookSecretSaved = a.WebhookSecretSaved,
        ClientSecretSaved = a.ClientSecretSaved, UpdatedAt = a.UpdatedAt is { } at ? Timestamp.FromDateTimeOffset(at) : null, UserLogin = a.UserLogin,
        WebhookPath = a.WebhookPath,
    };

    private static V1.TaskGitHubSettings ToProto(TaskGitHubSettings s) => new()
    {
        Mode = s.Mode, TokenSaved = s.TokenSaved, TokenLogin = s.TokenLogin, WebhookSecretSaved = s.WebhookSecretSaved,
        UpdatedAt = s.UpdatedAt is { } at ? Timestamp.FromDateTimeOffset(at) : null,
    };

    private static V1.TaskPr ToProto(TaskPrRow p)
    {
        var pr = new V1.TaskPr
        {
            Id = p.Id.ToString(), RepoId = p.RepoId.ToString(), Repo = $"{p.Owner}/{p.Name}", Number = p.Number, Title = p.Title, HeadRef = p.HeadRef,
            HeadSha = p.HeadSha, State = p.State, Draft = p.Draft, Checks = p.Checks, AuthorLogin = p.AuthorLogin, Url = p.Url, LinkedBy = p.LinkedBy,
            MergeVia = p.MergeVia ?? "", MergeMethod = p.MergeMethod ?? "", MergedBy = p.MergedByLogin ?? "",
            MergedAt = p.MergedAt is { } at ? Timestamp.FromDateTimeOffset(at) : null, ReviewRounds = p.ReviewRounds, ChangesRequestedRounds = p.ChangesRounds,
            UpdatedAt = Timestamp.FromDateTimeOffset(p.GithubUpdatedAt),
        };
        if (p.Mergeable is { } mergeable) pr.Mergeable = mergeable;
        return pr;
    }

    private static V1.TaskPrReview ToProto(ReviewRow r) => new()
    {
        Id = r.Id.ToString(), PrId = r.PrId.ToString(), Source = r.Source, Author = r.Author, AuthorUserId = r.AuthorUserId?.ToString() ?? "", Verdict = r.Verdict,
        Body = r.Body, FindingsJson = r.Findings, HeadSha = r.HeadSha ?? "", SubmittedAt = Timestamp.FromDateTimeOffset(r.SubmittedAt),
    };
}
