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
            var v = EmbeddingClient.FromVector(c.Embedding);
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

    private static V1.KnowledgeSource ToProto(SourceRow s) => new()
    {
        Id = s.Id.ToString(), ThreadId = s.ThreadId?.ToString() ?? "", FileId = s.FileId.ToString(), Name = s.Name, MediaType = s.MediaType, Status = s.Status,
        Stage = s.Stage, Error = s.Error, Chunks = s.Chunks, Entities = s.Entities, Relations = s.Relations,
        CreatedAt = Timestamp.FromDateTimeOffset(s.CreatedAt), UpdatedAt = Timestamp.FromDateTimeOffset(s.UpdatedAt), OwnerUserId = s.OwnerUserId?.ToString() ?? "", InstanceWide = s.InstanceWide,
    };
}
