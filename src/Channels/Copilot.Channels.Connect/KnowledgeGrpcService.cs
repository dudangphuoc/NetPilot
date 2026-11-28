using Copilot.Cqrs;
using Copilot.Modules.Knowledge.Commands;
using Copilot.Modules.Knowledge.Ingestion;
using Copilot.Modules.Knowledge.Persistence;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using V1 = Copilot.Contracts.V1;

namespace Copilot.Channels.Connect;

/// <summary>KnowledgeService: maps proto messages to knowledge commands/queries (no logic here).</summary>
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
        var view = await mediator.Query(new GetGraphQuery(ProtoIds.Parse(r.WorkspaceId, "workspace_id"), r.Limit), context.CancellationToken);
        var response = new V1.GetGraphResponse { Entities = view.Entities, Relations = view.Relations };
        var nodes = new Dictionary<string, V1.GraphNode>();
        foreach (var e in view.Edges)
        {
            nodes.TryAdd(e[0], new V1.GraphNode { Key = e[0], Name = e[1], Type = e[2] });
            nodes.TryAdd(e[4], new V1.GraphNode { Key = e[4], Name = e[5], Type = e[6] });
            response.Edges.Add(new V1.GraphEdge { From = e[0], Type = e[3], To = e[4], SourceId = e[7] });
        }
        response.Nodes.AddRange(nodes.Values);
        return response;
    }

    private static V1.KnowledgeSource ToProto(SourceRow s) => new()
    {
        Id = s.Id.ToString(), ThreadId = s.ThreadId?.ToString() ?? "", FileId = s.FileId.ToString(), Name = s.Name, MediaType = s.MediaType, Status = s.Status,
        Stage = s.Stage, Error = s.Error, Chunks = s.Chunks, Entities = s.Entities, Relations = s.Relations,
        CreatedAt = Timestamp.FromDateTimeOffset(s.CreatedAt), UpdatedAt = Timestamp.FromDateTimeOffset(s.UpdatedAt), OwnerUserId = s.OwnerUserId?.ToString() ?? "", InstanceWide = s.InstanceWide,
    };
}
