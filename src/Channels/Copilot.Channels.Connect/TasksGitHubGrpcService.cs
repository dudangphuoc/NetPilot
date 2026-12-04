using Copilot.Cqrs;
using Copilot.Modules.Tasks.GitHub.Global;
using Copilot.Modules.Tasks.GitHub.Login;
using Copilot.Modules.Tasks.GitHub.Merge;
using Copilot.Modules.Tasks.GitHub.Persistence;
using Copilot.Modules.Tasks.GitHub.Prs;
using Copilot.Modules.Tasks.GitHub.Repos;
using Copilot.Modules.Tasks.GitHub.Reviews;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using V1 = Copilot.Contracts.V1;

namespace Copilot.Channels.Connect;

public sealed class TasksGitHubGrpcService(IMediator mediator) : V1.TasksGitHubService.TasksGitHubServiceBase
{
    public const string WebClient = "web";

    public override async Task<V1.ListGlobalGitHubConnectionsResponse> ListGlobalGitHubConnections(V1.ListGlobalGitHubConnectionsRequest r,
        ServerCallContext context)
    {
        var rows = await mediator.Query(new ListGlobalGitHubConnectionsQuery(), context.CancellationToken);
        var response = new V1.ListGlobalGitHubConnectionsResponse();
        response.Connections.AddRange(rows.Select(g => new V1.GlobalGitHubConnection
        {
            Id = g.Id.ToString(), Name = g.Name, Kind = g.Kind, AppId = g.AppId, ClientId = g.ClientId, TokenLogin = g.TokenLogin,
            ClientSecretSaved = g.ClientSecretSaved, WebhookPath = $"/api/webhooks/github/global/{g.Id}", Projects = g.Projects,
            UpdatedAt = Timestamp.FromDateTimeOffset(g.UpdatedAt), WebhookSecretSaved = g.WebhookSecretSaved, PollMinutes = g.PollMinutes,
            LastSyncedAt = g.LastSyncedAt is { } last ? Timestamp.FromDateTimeOffset(last) : null,
            NextSyncAt = g.NextSyncAt is { } next ? Timestamp.FromDateTimeOffset(next) : null,
        }));
        return response;
    }

    public override async Task<V1.SaveGlobalGitHubConnectionResponse> SaveGlobalGitHubConnection(V1.SaveGlobalGitHubConnectionRequest r,
        ServerCallContext context)
    {
        var id = await mediator.Send(new SaveGlobalGitHubConnectionCommand(ProtoIds.ParseOptional(r.Id, "id"), r.Name, r.Kind, r.AppId, r.ClientId,
            r.PrivateKeyPem, r.ClientSecret, r.Token, r.WebhookSecret, r.PollMinutes), context.CancellationToken);
        return new V1.SaveGlobalGitHubConnectionResponse { Id = id.ToString() };
    }

    public override async Task<V1.DeleteGlobalGitHubConnectionResponse> DeleteGlobalGitHubConnection(V1.DeleteGlobalGitHubConnectionRequest r,
        ServerCallContext context)
    {
        await mediator.Send(new DeleteGlobalGitHubConnectionCommand(ProtoIds.Parse(r.Id, "id")), context.CancellationToken);
        return new V1.DeleteGlobalGitHubConnectionResponse();
    }

    public override async Task<V1.SyncGlobalGitHubConnectionResponse> SyncGlobalGitHubConnection(V1.SyncGlobalGitHubConnectionRequest r,
        ServerCallContext context) =>
        new() { Repos = await mediator.Send(new SyncGlobalGitHubConnectionCommand(ProtoIds.Parse(r.Id, "id")), context.CancellationToken) };

    public override async Task<V1.TestGlobalGitHubConnectionResponse> TestGlobalGitHubConnection(V1.TestGlobalGitHubConnectionRequest r,
        ServerCallContext context)
    {
        var t = await mediator.Query(new TestGlobalGitHubConnectionQuery(ProtoIds.Parse(r.Id, "id")), context.CancellationToken);
        var response = new V1.TestGlobalGitHubConnectionResponse { Ok = t.Ok, Kind = t.Kind, Account = t.Account };
        response.Problems.AddRange(t.Problems);
        return response;
    }

    public override async Task<V1.GetProjectGitHubResponse> GetProjectGitHub(V1.GetProjectGitHubRequest r, ServerCallContext context)
    {
        var g = await mediator.Query(new GetProjectGitHubQuery(ProtoIds.Parse(r.ProjectId, "project_id")), context.CancellationToken);
        return new V1.GetProjectGitHubResponse
        {
            Github = new V1.ProjectGitHub
            {
                GlobalConnectionId = g.GlobalConnectionId?.ToString() ?? "", Name = g.Name, Kind = g.Kind, UserLogin = g.UserLogin,
                UpdatedAt = g.UpdatedAt is { } at ? Timestamp.FromDateTimeOffset(at) : null,
            },
        };
    }

    public override async Task<V1.SetProjectGitHubResponse> SetProjectGitHub(V1.SetProjectGitHubRequest r, ServerCallContext context)
    {
        await mediator.Send(new SetProjectGitHubCommand(ProtoIds.Parse(r.ProjectId, "project_id"), ProtoIds.Parse(r.GlobalConnectionId, "global_connection_id")),
            context.CancellationToken);
        return new V1.SetProjectGitHubResponse();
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
