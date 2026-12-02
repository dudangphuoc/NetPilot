using Copilot.Cqrs;
using Copilot.Modules.Knowledge.Context;
using Copilot.Modules.Knowledge.Context.Commands;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using V1 = Copilot.Contracts.V1;

namespace Copilot.Channels.Connect;

public sealed class ContextGrpcService(IMediator mediator) : V1.ContextService.ContextServiceBase
{
    public override async Task<V1.ListContextPacksResponse> ListContextPacks(V1.ListContextPacksRequest r, ServerCallContext context)
    {
        var packs = await mediator.Query(new ListContextPacksQuery(ProtoIds.ParseOptional(r.WorkspaceId, "workspace_id")), context.CancellationToken);
        var response = new V1.ListContextPacksResponse();
        response.Packs.AddRange(packs.Select(ToProto));
        return response;
    }

    public override async Task<V1.SaveContextPackResponse> SaveContextPack(V1.SaveContextPackRequest r, ServerCallContext context)
    {
        var pack = await mediator.Send(new SaveContextPackCommand(ProtoIds.ParseOptional(r.Id, "id"), r.Layer, ProtoIds.ParseOptional(r.WorkspaceId, "workspace_id"),
            r.Name, r.Title, r.Description, r.AutoInject, r.McpServer), context.CancellationToken);
        return new V1.SaveContextPackResponse { Pack = ToProto(pack) };
    }

    public override async Task<V1.DeleteContextPackResponse> DeleteContextPack(V1.DeleteContextPackRequest r, ServerCallContext context)
    {
        await mediator.Send(new DeleteContextPackCommand(ProtoIds.Parse(r.Id, "id")), context.CancellationToken);
        return new V1.DeleteContextPackResponse();
    }

    public override async Task<V1.ListContextItemsResponse> ListContextItems(V1.ListContextItemsRequest r, ServerCallContext context)
    {
        var page = await mediator.Query(new ListContextItemsQuery(ProtoIds.Parse(r.PackId, "pack_id"), r.Kind, r.Query, r.After, r.Limit), context.CancellationToken);
        var response = new V1.ListContextItemsResponse { Next = page.Next };
        response.Items.AddRange(page.Items.Select(i => ToProto(i, false)));
        return response;
    }

    public override async Task<V1.GetContextItemResponse> GetContextItem(V1.GetContextItemRequest r, ServerCallContext context) => new()
    {
        Item = ToProto(await mediator.Query(new GetContextItemQuery(ProtoIds.Parse(r.Id, "id"), r.Version), context.CancellationToken), true),
    };

    public override async Task<V1.SaveContextItemResponse> SaveContextItem(V1.SaveContextItemRequest r, ServerCallContext context)
    {
        var item = await mediator.Send(new SaveContextItemCommand(ProtoIds.ParseOptional(r.Id, "id"), ProtoIds.ParseOptional(r.PackId, "pack_id"), r.Path, r.Kind,
            r.Title, r.Summary, r.Content), context.CancellationToken);
        return new V1.SaveContextItemResponse { Item = ToProto(item, true) };
    }

    public override async Task<V1.DeleteContextItemResponse> DeleteContextItem(V1.DeleteContextItemRequest r, ServerCallContext context)
    {
        await mediator.Send(new DeleteContextItemCommand(ProtoIds.Parse(r.Id, "id")), context.CancellationToken);
        return new V1.DeleteContextItemResponse();
    }

    public override async Task<V1.ListContextItemVersionsResponse> ListContextItemVersions(V1.ListContextItemVersionsRequest r, ServerCallContext context)
    {
        var versions = await mediator.Query(new ListContextItemVersionsQuery(ProtoIds.Parse(r.Id, "id")), context.CancellationToken);
        var response = new V1.ListContextItemVersionsResponse();
        response.Versions.AddRange(versions.Select(v => new V1.ContextItemVersion
        {
            Version = v.Version, ContentSha256 = v.ContentSha256, CreatedBy = v.CreatedBy.ToString(), CreatedAt = Timestamp.FromDateTimeOffset(v.CreatedAt),
        }));
        return response;
    }

    public override async Task<V1.SearchContextResponse> SearchContext(V1.SearchContextRequest r, ServerCallContext context)
    {
        var hits = await mediator.Query(new SearchContextQuery(ProtoIds.ParseOptional(r.WorkspaceId, "workspace_id"), r.Query, r.Limit), context.CancellationToken);
        var response = new V1.SearchContextResponse();
        response.Hits.AddRange(hits.Select(h => new V1.ContextHit { Item = ToProto(h.Entry), Score = h.Score, Snippet = h.Snippet }));
        return response;
    }

    public override async Task<V1.GetContextSettingsResponse> GetContextSettings(V1.GetContextSettingsRequest r, ServerCallContext context) => new()
    {
        Settings = ToProto(await mediator.Query(new GetContextSettingsQuery(), context.CancellationToken)),
    };

    public override async Task<V1.SetContextSettingsResponse> SetContextSettings(V1.SetContextSettingsRequest r, ServerCallContext context)
    {
        var s = r.Settings ?? throw new InvalidArgumentException("VALIDATION_FAILED", "settings: required");
        var saved = await mediator.Send(new SetContextSettingsCommand(new ContextSettingsValues(s.SharedTokens, s.WorkspaceTokens, s.PersonalTokens, s.McpTokens,
            s.SummaryTokens, s.StaleDays, s.KeepVersions)), context.CancellationToken);
        return new V1.SetContextSettingsResponse { Settings = ToProto(saved) };
    }

    public override async Task<V1.PreviewContextResponse> PreviewContext(V1.PreviewContextRequest r, ServerCallContext context)
    {
        var preview = await mediator.Query(new PreviewContextQuery(ProtoIds.ParseOptional(r.WorkspaceId, "workspace_id"), r.Question, [.. r.McpServers]),
            context.CancellationToken);
        var response = new V1.PreviewContextResponse { Text = preview.Text, Tokens = preview.Tokens };
        response.Attached.AddRange(preview.Attached);
        return response;
    }

    private static V1.ContextPack ToProto(ContextPackView view)
    {
        var p = view.Pack;
        return new V1.ContextPack
        {
            Id = p.Id.ToString(), Layer = p.Layer, WorkspaceId = p.WorkspaceId?.ToString() ?? "", OwnerUserId = p.OwnerUserId?.ToString() ?? "", Name = p.Name,
            Title = p.Title, Description = p.Description, AutoInject = p.AutoInject, McpServer = p.McpServer, Version = p.Version, Items = p.Items,
            StaleItems = p.StaleItems, Editable = view.Editable, Connectors = p.Connectors, CreatedAt = Timestamp.FromDateTimeOffset(p.CreatedAt),
            UpdatedAt = Timestamp.FromDateTimeOffset(p.UpdatedAt),
        };
    }

    private static V1.ContextItem ToProto(ContextItemView view, bool withContent)
    {
        var i = view.Item;
        return new V1.ContextItem
        {
            Id = i.Id.ToString(), PackId = i.PackId.ToString(), Uri = view.Uri, Path = i.Path, Kind = i.Kind, KindManual = i.KindManual, Title = i.Title, Summary = i.Summary,
            SummaryManual = i.SummaryManual, SummaryTokens = view.SummaryTokens, Content = withContent ? i.Content : "", ContentSha256 = i.ContentSha256,
            Version = i.Version, EmbedStatus = i.EmbedStatus, EmbedError = i.EmbedError, Stale = i.Stale,
            LastUsedAt = i.LastUsedAt is { } used ? Timestamp.FromDateTimeOffset(used) : null, ConnectorId = i.ConnectorId?.ToString() ?? "",
            CreatedAt = Timestamp.FromDateTimeOffset(i.CreatedAt), UpdatedAt = Timestamp.FromDateTimeOffset(i.UpdatedAt),
        };
    }

    private static V1.ContextItem ToProto(ContextEntry e) => new()
    {
        Id = e.Id.ToString(), Uri = e.Uri, Path = e.Path, Kind = e.Kind, Title = e.Title, Summary = e.Summary, Version = e.Version, Stale = e.Stale,
        SummaryTokens = ContextTokens.Estimate($"- {e.Uri} [{e.Kind}] {e.Title} — {e.Summary}"),
    };

    private static V1.ContextSettings ToProto(ContextSettingsValues s) => new()
    {
        SharedTokens = s.SharedTokens, WorkspaceTokens = s.WorkspaceTokens, PersonalTokens = s.PersonalTokens, McpTokens = s.McpTokens,
        SummaryTokens = s.SummaryTokens, StaleDays = s.StaleDays, KeepVersions = s.KeepVersions,
    };
}
