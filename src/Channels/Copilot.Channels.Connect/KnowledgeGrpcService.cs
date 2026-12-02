using Copilot.Cqrs;
using Copilot.Modules.Knowledge.Commands;
using Copilot.Modules.Knowledge.Ingestion;
using Copilot.Modules.Knowledge.Persistence;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using V1 = Copilot.Contracts.V1;

namespace Copilot.Channels.Connect;

public sealed class KnowledgeGrpcService(IMediator mediator) : V1.KnowledgeService.KnowledgeServiceBase
{
    public override async Task<V1.AddSourceResponse> AddSource(V1.AddSourceRequest r, ServerCallContext context) => new()
    {
        SourceId = (await mediator.Send(new AddSourceCommand(ProtoIds.Parse(r.WorkspaceId, "workspace_id"), ProtoIds.Parse(r.FileId, "file_id"), r.Private, r.InstanceWide), context.CancellationToken)).ToString(),
    };

    public override async Task<V1.ListSourcesResponse> ListSources(V1.ListSourcesRequest r, ServerCallContext context)
    {
        var scope = r.Scope.Length > 0 ? r.Scope : r.IncludeThreads ? "all" : "workspace";
        var page = await mediator.Query(new ListSourcesQuery(ProtoIds.Parse(r.WorkspaceId, "workspace_id"), scope, r.Query, r.BeforeAt?.ToDateTimeOffset(),
            ProtoIds.ParseOptional(r.BeforeId, "before_id"), r.Limit > 0 ? r.Limit : 50, r.Mine), context.CancellationToken);
        var response = new V1.ListSourcesResponse
        {
            More = page.More,
            Counts = new V1.SourceCounts { Workspace = page.Counts.Workspace, Private = page.Counts.Private, Threads = page.Counts.Threads, Chunks = page.Counts.Chunks,
                Instance = page.Counts.Instance },
        };
        response.Sources.AddRange(page.Sources.Select(ToProto));
        return response;
    }

    public override async Task<V1.GetSourceResponse> GetSource(V1.GetSourceRequest r, ServerCallContext context)
    {
        var detail = await mediator.Query(new GetSourceQuery(ProtoIds.Parse(r.WorkspaceId, "workspace_id"), ProtoIds.Parse(r.SourceId, "source_id")), context.CancellationToken);
        var response = new V1.GetSourceResponse { Source = ToProto(detail.Source) };
        foreach (var c in detail.Chunks)
        {
            var v = c.Embedding;
            var chunk = new V1.Chunk { Id = c.Id.ToString(), Ordinal = c.Ordinal, Text = c.Text, Dimensions = v.Length, Norm = MathF.Sqrt(v.Sum(x => x * x)) };
            chunk.Preview.AddRange(v.Take(16));
            response.Chunks.Add(chunk);
        }
        return response;
    }

    public override async Task<V1.DeleteSourceResponse> DeleteSource(V1.DeleteSourceRequest r, ServerCallContext context)
    {
        await mediator.Send(new DeleteSourceCommand(ProtoIds.Parse(r.WorkspaceId, "workspace_id"), ProtoIds.Parse(r.SourceId, "source_id")), context.CancellationToken);
        return new V1.DeleteSourceResponse();
    }

    public override async Task<V1.ReprocessSourceResponse> ReprocessSource(V1.ReprocessSourceRequest r, ServerCallContext context)
    {
        await mediator.Send(new ReprocessSourceCommand(ProtoIds.Parse(r.WorkspaceId, "workspace_id"), ProtoIds.Parse(r.SourceId, "source_id")), context.CancellationToken);
        return new V1.ReprocessSourceResponse();
    }

    public override async Task<V1.SearchResponse> Search(V1.SearchRequest r, ServerCallContext context)
    {
        var result = await mediator.Query(new SearchKnowledgeQuery(ProtoIds.Parse(r.WorkspaceId, "workspace_id"), r.Query, r.Limit > 0 ? r.Limit : 8), context.CancellationToken);
        var response = new V1.SearchResponse();
        response.Hits.AddRange(result.Hits.Select(h => new V1.SearchHit
        {
            ChunkId = h.Id.ToString(), SourceId = h.SourceId.ToString(), SourceName = h.SourceName, Ordinal = h.Ordinal, Text = h.Text, Score = h.Score,
        }));
        response.Facts.AddRange(result.Related.Select(f => new V1.GraphFact { From = f[0], Relation = f[1], To = f[2] }));
        return response;
    }

    public override async Task<V1.GetGraphResponse> GetGraph(V1.GetGraphRequest r, ServerCallContext context)
    {
        var view = await mediator.Query(new GetGraphQuery(ProtoIds.Parse(r.WorkspaceId, "workspace_id"), r.Limit, [.. r.Types_], r.Query,
            ProtoIds.ParseOptional(r.SourceId, "source_id"), r.Focus), context.CancellationToken);
        var response = new V1.GetGraphResponse { Entities = view.Entities, Relations = view.Relations, Truncated = view.Truncated };
        response.Nodes.AddRange(view.Nodes.Select(n => new V1.GraphNode { Key = n.Key, Name = n.Name, Type = n.Type, Degree = n.Degree }));
        response.Edges.AddRange(view.Edges.Select(e => new V1.GraphEdge { From = e.From, To = e.To, Type = e.Type, SourceId = e.SourceId.ToString() }));
        response.Types_.AddRange(view.Types.Select(t => new V1.GraphTypeCount { Type = t.Type, Count = t.Count }));
        return response;
    }

    public override async Task<V1.ListStoresResponse> ListStores(V1.ListStoresRequest r, ServerCallContext context)
    {
        var rows = await mediator.Query(new ListStoresQuery(ProtoIds.ParseOptional(r.WorkspaceId, "workspace_id")), context.CancellationToken);
        var response = new V1.ListStoresResponse();
        response.Stores.AddRange(rows.Select(ToProto));
        return response;
    }

    public override async Task<V1.SaveStoreResponse> SaveStore(V1.SaveStoreRequest r, ServerCallContext context) => new()
    {
        Store = ToProto(await mediator.Send(new SaveStoreCommand(ProtoIds.ParseOptional(r.WorkspaceId, "workspace_id"), ProtoIds.ParseOptional(r.Id, "id"), r.Name, r.Kind,
            r.Endpoint, r.Collection, r.Secret, r.IsDefault), context.CancellationToken)),
    };

    public override async Task<V1.DeleteStoreResponse> DeleteStore(V1.DeleteStoreRequest r, ServerCallContext context)
    {
        await mediator.Send(new DeleteStoreCommand(ProtoIds.ParseOptional(r.WorkspaceId, "workspace_id"), ProtoIds.Parse(r.Id, "id")), context.CancellationToken);
        return new V1.DeleteStoreResponse();
    }

    public override async Task<V1.TestStoreResponse> TestStore(V1.TestStoreRequest r, ServerCallContext context)
    {
        var test = await mediator.Query(new TestStoreQuery(ProtoIds.ParseOptional(r.WorkspaceId, "workspace_id"), ProtoIds.Parse(r.Id, "id")), context.CancellationToken);
        return new V1.TestStoreResponse { Ok = test.Ok, Error = test.Error, LatencyMs = test.LatencyMs };
    }

    public override async Task<V1.GetWorkspaceStoreResponse> GetWorkspaceStore(V1.GetWorkspaceStoreRequest r, ServerCallContext context)
    {
        var view = await mediator.Query(new GetWorkspaceStoreQuery(ProtoIds.Parse(r.WorkspaceId, "workspace_id")), context.CancellationToken);
        return new V1.GetWorkspaceStoreResponse
        {
            Status = ToProto(view.Status), Quota = ToProto(view.Quota), WorkspaceQuota = view.WorkspaceQuota is { } own ? ToProto(own) : null,
            InstanceDefault = ToProto(view.InstanceDefault),
        };
    }

    public override async Task<V1.SetWorkspaceStoreResponse> SetWorkspaceStore(V1.SetWorkspaceStoreRequest r, ServerCallContext context) => new()
    {
        Status = ToProto(await mediator.Send(new SetWorkspaceStoreCommand(ProtoIds.Parse(r.WorkspaceId, "workspace_id"), ProtoIds.Parse(r.StoreId, "store_id")),
            context.CancellationToken)),
    };

    public override async Task<V1.SetQuotaResponse> SetQuota(V1.SetQuotaRequest r, ServerCallContext context)
    {
        await mediator.Send(new SetQuotaCommand(ProtoIds.ParseOptional(r.WorkspaceId, "workspace_id"), r.Quota?.MaxChunks ?? 0, r.Quota?.MaxPackBytes ?? 0, r.Clear),
            context.CancellationToken);
        return new V1.SetQuotaResponse();
    }

    public override async Task<V1.KnowledgeServiceListConnectorsResponse> ListConnectors(V1.KnowledgeServiceListConnectorsRequest r, ServerCallContext context)
    {
        var rows = await mediator.Query(new ListConnectorsQuery(ProtoIds.Parse(r.WorkspaceId, "workspace_id")), context.CancellationToken);
        var response = new V1.KnowledgeServiceListConnectorsResponse();
        response.Connectors.AddRange(rows.Select(ToProto));
        return response;
    }

    public override async Task<V1.SaveConnectorResponse> SaveConnector(V1.SaveConnectorRequest r, ServerCallContext context) => new()
    {
        Connector = ToProto(await mediator.Send(new SaveConnectorCommand(ProtoIds.Parse(r.WorkspaceId, "workspace_id"), Draft(r)), context.CancellationToken)),
    };

    public override async Task<V1.DeleteConnectorResponse> DeleteConnector(V1.DeleteConnectorRequest r, ServerCallContext context)
    {
        await mediator.Send(new DeleteConnectorCommand(ProtoIds.Parse(r.WorkspaceId, "workspace_id"), ProtoIds.Parse(r.Id, "id"), r.KeepSources), context.CancellationToken);
        return new V1.DeleteConnectorResponse();
    }

    public override async Task<V1.TestConnectorResponse> TestConnector(V1.TestConnectorRequest r, ServerCallContext context)
    {
        var draft = r.Connector ?? new V1.SaveConnectorRequest();
        var test = await mediator.Query(new TestConnectorQuery(ProtoIds.Parse(draft.WorkspaceId, "connector.workspace_id"), Draft(draft), r.ScheduleOnly),
            context.CancellationToken);
        var response = new V1.TestConnectorResponse { Ok = test.Ok, Message = test.Message };
        response.Sample.AddRange(test.Sample);
        response.NextRuns.AddRange(test.NextRuns.Select(Timestamp.FromDateTimeOffset));
        return response;
    }

    public override async Task<V1.RunConnectorResponse> RunConnector(V1.RunConnectorRequest r, ServerCallContext context)
    {
        await mediator.Send(new RunConnectorCommand(ProtoIds.Parse(r.WorkspaceId, "workspace_id"), ProtoIds.Parse(r.Id, "id")), context.CancellationToken);
        return new V1.RunConnectorResponse();
    }

    public override async Task<V1.ListConnectorRunsResponse> ListConnectorRuns(V1.ListConnectorRunsRequest r, ServerCallContext context)
    {
        var runs = await mediator.Query(new ListConnectorRunsQuery(ProtoIds.Parse(r.WorkspaceId, "workspace_id"), ProtoIds.Parse(r.ConnectorId, "connector_id"),
            r.Limit), context.CancellationToken);
        var response = new V1.ListConnectorRunsResponse();
        response.Runs.AddRange(runs.Select(ToProto));
        return response;
    }

    public override async Task<V1.UpsertDocumentResponse> UpsertDocument(V1.UpsertDocumentRequest r, ServerCallContext context)
    {
        var result = await mediator.Send(new UpsertDocumentCommand(ProtoIds.Parse(r.WorkspaceId, "workspace_id"), ProtoIds.Parse(r.ConnectorId, "connector_id"),
            r.ExternalId, r.Version, r.Name, r.MediaType, r.Content.ToByteArray()), context.CancellationToken);
        return new V1.UpsertDocumentResponse { SourceId = result.SourceId.ToString(), Result = result.Result };
    }

    public override async Task<V1.DeleteDocumentResponse> DeleteDocument(V1.DeleteDocumentRequest r, ServerCallContext context) => new()
    {
        Deleted = await mediator.Send(new DeleteDocumentCommand(ProtoIds.Parse(r.WorkspaceId, "workspace_id"), ProtoIds.Parse(r.ConnectorId, "connector_id"),
            r.ExternalId), context.CancellationToken),
    };

    private static ConnectorDraft Draft(V1.SaveConnectorRequest r) => new(ProtoIds.ParseOptional(r.Id, "id"), r.Name, r.Kind, r.Scope,
        new Dictionary<string, string>(r.Config), r.Secret, r.Cron, r.Timezone, r.Enabled, r.KeepDeleted, r.MaxDocuments, r.Target,
        ProtoIds.ParseOptional(r.ContextPackId, "context_pack_id"));

    private static V1.KnowledgeConnector ToProto(ConnectorView c)
    {
        var proto = new V1.KnowledgeConnector
        {
            Id = c.Id.ToString(), WorkspaceId = c.WorkspaceId.ToString(), Name = c.Name, Kind = c.Kind, Scope = c.Scope, SecretHint = c.SecretHint, HasSecret = c.HasSecret,
            Cron = c.Cron, Timezone = c.Timezone, Enabled = c.Enabled, KeepDeleted = c.KeepDeleted, MaxDocuments = c.MaxDocuments,
            OwnerUserId = c.OwnerUserId?.ToString() ?? "", NextRunAt = c.NextRunAt is { } next ? Timestamp.FromDateTimeOffset(next) : null, Running = c.Running,
            LastRun = c.LastRun is { } run ? ToProto(run) : null, Documents = c.Documents, CreatedAt = Timestamp.FromDateTimeOffset(c.CreatedAt),
            UpdatedAt = Timestamp.FromDateTimeOffset(c.UpdatedAt), Target = c.Target, ContextPackId = c.ContextPackId?.ToString() ?? "",
        };
        foreach (var (key, value) in c.Config) proto.Config[key] = value;
        return proto;
    }

    private static V1.ConnectorRun ToProto(ConnectorRunRow r) => new()
    {
        Id = r.Id.ToString(), ConnectorId = r.ConnectorId.ToString(), Status = r.Status, Trigger = r.Trigger, Cursor = r.Cursor, Added = r.Added, Updated = r.Updated,
        Deleted = r.Deleted, Skipped = r.Skipped, Failed = r.Failed, Error = r.Error, StartedAt = Timestamp.FromDateTimeOffset(r.StartedAt),
        FinishedAt = r.FinishedAt is { } at ? Timestamp.FromDateTimeOffset(at) : null,
    };

    private static V1.KnowledgeStore ToProto(StoreRow s) => new()
    {
        Id = s.Id.ToString(), Name = s.Name, Kind = s.Kind, Scope = s.WorkspaceId is null ? "instance" : "workspace", WorkspaceId = s.WorkspaceId?.ToString() ?? "",
        Endpoint = s.Endpoint, Collection = s.Collection, SecretHint = s.SecretHint, IsDefault = s.IsDefault, CreatedAt = Timestamp.FromDateTimeOffset(s.CreatedAt),
        Workspaces = s.Workspaces,
    };

    private static V1.WorkspaceStoreStatus ToProto(StoreStatusRow s) => new()
    {
        StoreId = s.StoreId.ToString(), StoreName = s.StoreName, State = s.State, TargetStoreId = s.TargetStoreId?.ToString() ?? "", TargetStoreName = s.TargetStoreName,
        SourcesTotal = s.SourcesTotal, SourcesDone = s.SourcesDone, Error = s.Error, UpdatedAt = s.UpdatedAt is { } at ? Timestamp.FromDateTimeOffset(at) : null,
        Chunks = s.Chunks, PackBytes = s.PackBytes,
    };

    private static V1.KnowledgeQuota ToProto(QuotaLimit q) => new() { MaxChunks = q.MaxChunks, MaxPackBytes = q.MaxPackBytes };

    private static V1.KnowledgeSource ToProto(SourceRow s) => new()
    {
        Id = s.Id.ToString(), ThreadId = s.ThreadId?.ToString() ?? "", FileId = s.FileId.ToString(), Name = s.Name, MediaType = s.MediaType, Status = s.Status,
        Stage = s.Stage, Error = s.Error, Chunks = s.Chunks, Entities = s.Entities, Relations = s.Relations,
        CreatedAt = Timestamp.FromDateTimeOffset(s.CreatedAt), UpdatedAt = Timestamp.FromDateTimeOffset(s.UpdatedAt), OwnerUserId = s.OwnerUserId?.ToString() ?? "", InstanceWide = s.InstanceWide,
        ConnectorId = s.ConnectorId?.ToString() ?? "", ExternalId = s.ExternalId ?? "", Version = s.Version, ConnectorName = s.ConnectorName,
    };
}
