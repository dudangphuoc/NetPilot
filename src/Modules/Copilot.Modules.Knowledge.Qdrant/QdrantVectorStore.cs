using Copilot.Cqrs;
using Copilot.Modules.Knowledge.Stores;
using Grpc.Core;
using Grpc.Core.Interceptors;
using Grpc.Net.Client;
using Qdrant.Client;
using Qdrant.Client.Grpc;
using static Qdrant.Client.Grpc.Conditions;

namespace Copilot.Modules.Knowledge.Qdrant;

public sealed class QdrantVectorStore : IVectorStore, IDisposable
{
    private const string DefaultCollection = "copilot_knowledge";
    private const int DefaultDimensions = 1024;
    private const int DefaultPort = 6334;
    private const int UpsertBatch = 256;
    private const uint ScrollPage = 256;
    private const string WorkspaceKey = "workspace_id";
    private const string SourceKey = "source_id";
    private const string OwnerKey = "owner_user_id";
    private const string ThreadKey = "thread_id";
    private const string InstanceWideKey = "instance_wide";
    private const string OrdinalKey = "ordinal";
    private const string TextKey = "text";
    private const string TextHashKey = "text_hash";

    private readonly QdrantClient _client;
    private readonly GrpcChannel? _channel;
    private readonly string _collection;
    private readonly ulong _dimensions;

    public QdrantVectorStore(VectorStoreSettings settings)
    {
        _collection = string.IsNullOrWhiteSpace(settings.Collection) ? DefaultCollection : settings.Collection.Trim();
        _dimensions = (ulong)(settings.Dimensions > 0 ? settings.Dimensions : DefaultDimensions);
        var address = Address(settings.Endpoint);
        var apiKey = string.IsNullOrEmpty(settings.Secret) ? null : settings.Secret;
        if (settings.Guard is { } guard)
        {
            _channel = GrpcChannel.ForAddress(address, new GrpcChannelOptions
            {
                HttpHandler = guard.CreateHandler(),
            });
            var invoker = apiKey is null ? _channel.CreateCallInvoker() : _channel.Intercept(metadata => { metadata.Add("api-key", apiKey); return metadata; });
            _client = new QdrantClient(new QdrantGrpcClient(invoker), TimeSpan.FromMinutes(1));
        }
        else _client = new QdrantClient(address, apiKey, TimeSpan.FromMinutes(1));
    }

    public async Task EnsureAsync(CancellationToken ct)
    {
        if (!await _client.CollectionExistsAsync(_collection, ct)) await CreateCollectionAsync(ct);
        var info = await _client.GetCollectionInfoAsync(_collection, ct);
        var vectors = info.Config.Params.VectorsConfig;
        if (vectors.ConfigCase != VectorsConfig.ConfigOneofCase.Params)
            throw new PreconditionException("KNOWLEDGE_STORE_INCOMPATIBLE", $"Qdrant collection '{_collection}' uses named vectors; a single unnamed vector is required");
        if (vectors.Params.Size != _dimensions)
            throw new PreconditionException("KNOWLEDGE_STORE_INCOMPATIBLE",
                $"Qdrant collection '{_collection}' has {vectors.Params.Size} dimensions, expected {_dimensions}");
        if (vectors.Params.Distance != Distance.Cosine)
            throw new PreconditionException("KNOWLEDGE_STORE_INCOMPATIBLE", $"Qdrant collection '{_collection}' uses {vectors.Params.Distance} distance, expected Cosine");
        var schema = info.PayloadSchema;
        if (!schema.ContainsKey(WorkspaceKey))
            await _client.CreatePayloadIndexAsync(_collection, WorkspaceKey, PayloadSchemaType.Keyword,
                new PayloadIndexParams { KeywordIndexParams = new KeywordIndexParams { IsTenant = true } }, cancellationToken: ct);
        foreach (var key in (string[])[SourceKey, OwnerKey, ThreadKey])
            if (!schema.ContainsKey(key))
                await _client.CreatePayloadIndexAsync(_collection, key, PayloadSchemaType.Keyword, cancellationToken: ct);
    }

    public async Task ReplaceSourceAsync(Guid workspaceId, SourceMeta source, IReadOnlyList<VectorChunk> chunks, CancellationToken ct)
    {
        var wrong = chunks.FirstOrDefault(c => (ulong)c.Embedding.Length != _dimensions);
        if (wrong is not null)
            throw new PreconditionException("KNOWLEDGE_STORE_INCOMPATIBLE", $"Chunk embedding has {wrong.Embedding.Length} dimensions, expected {_dimensions}");
        await _client.DeleteAsync(_collection, SourceFilter(workspaceId, source.SourceId), cancellationToken: ct);
        var workspace = workspaceId.ToString();
        var sourceId = source.SourceId.ToString();
        var owner = Key(source.OwnerUserId);
        var thread = Key(source.ThreadId);
        foreach (var batch in chunks.Chunk(UpsertBatch))
        {
            List<PointStruct> points = [with(capacity: batch.Length)];
            foreach (var chunk in batch)
            {
                var point = new PointStruct { Id = chunk.Id, Vectors = chunk.Embedding };
                point.Payload[WorkspaceKey] = workspace;
                point.Payload[SourceKey] = sourceId;
                point.Payload[OwnerKey] = owner;
                point.Payload[ThreadKey] = thread;
                point.Payload[InstanceWideKey] = source.InstanceWide;
                point.Payload[OrdinalKey] = chunk.Ordinal;
                point.Payload[TextKey] = chunk.Text;
                point.Payload[TextHashKey] = chunk.TextHash;
                points.Add(point);
            }
            await _client.UpsertAsync(_collection, points, cancellationToken: ct);
        }
    }

    public Task DeleteSourceAsync(Guid workspaceId, Guid sourceId, CancellationToken ct) =>
        _client.DeleteAsync(_collection, SourceFilter(workspaceId, sourceId), cancellationToken: ct);

    public async Task<List<VectorHit>> SearchAsync(Guid workspaceId, Guid? userId, Guid? threadId, float[] vector, int limit, CancellationToken ct)
    {
        if (limit <= 0) return [];
        var filter = WorkspaceFilter(workspaceId);
        filter.Must.Add(Match(OwnerKey, Visible(userId)));
        filter.Must.Add(Match(ThreadKey, Visible(threadId)));
        var points = await _client.QueryAsync(_collection, vector, filter: filter, limit: (ulong)limit, payloadSelector: true, vectorsSelector: false,
            cancellationToken: ct);
        List<VectorHit> hits = [with(capacity: points.Count)];
        foreach (var p in points)
            hits.Add(new VectorHit(Guid.Parse(p.Id.Uuid), Guid.Parse(p.Payload[SourceKey].StringValue), (int)p.Payload[OrdinalKey].IntegerValue,
                p.Payload[TextKey].StringValue, p.Score));
        return hits;
    }

    public async Task<List<VectorChunk>> ExportSourceAsync(Guid workspaceId, Guid sourceId, CancellationToken ct)
    {
        var filter = SourceFilter(workspaceId, sourceId);
        List<VectorChunk> chunks = [];
        PointId? offset = null;
        do
        {
            var page = await _client.ScrollAsync(_collection, filter, ScrollPage, offset, payloadSelector: true, vectorsSelector: true, cancellationToken: ct);
            foreach (var p in page.Result)
            {
                var dense = p.Vectors?.Vector?.GetDenseVector()
                    ?? throw new PreconditionException("KNOWLEDGE_STORE_INCOMPATIBLE", $"Qdrant point {p.Id.Uuid} in collection '{_collection}' has no dense vector");
                chunks.Add(new VectorChunk(Guid.Parse(p.Id.Uuid), (int)p.Payload[OrdinalKey].IntegerValue, p.Payload[TextKey].StringValue,
                    p.Payload[TextHashKey].StringValue, [.. dense.Data]));
            }
            offset = page.NextPageOffset;
        } while (offset is not null);
        chunks.Sort((a, b) => a.Ordinal.CompareTo(b.Ordinal));
        return chunks;
    }

    public async Task<long> CountAsync(Guid workspaceId, CancellationToken ct) =>
        (long)await _client.CountAsync(_collection, WorkspaceFilter(workspaceId), exact: true, cancellationToken: ct);

    public Task DropWorkspaceAsync(Guid workspaceId, CancellationToken ct) =>
        _client.DeleteAsync(_collection, WorkspaceFilter(workspaceId), cancellationToken: ct);

    public void Dispose()
    {
        _client.Dispose();
        _channel?.Dispose();
    }

    private async Task CreateCollectionAsync(CancellationToken ct)
    {
        try
        {
            await _client.CreateCollectionAsync(_collection, CollectionVectors(), quantizationConfig: Quantization(), cancellationToken: ct);
        }
        catch (RpcException)
        {
            if (!await _client.CollectionExistsAsync(_collection, ct)) throw;
        }
    }

#pragma warning disable CS0612
    private VectorParams CollectionVectors() =>
        new() { Size = _dimensions, Distance = Distance.Cosine, Memory = Memory.Cold, OnDisk = true };

    private static QuantizationConfig Quantization() =>
        new() { Scalar = new ScalarQuantization { Type = QuantizationType.Int8, Memory = Memory.Pinned, AlwaysRam = true } };
#pragma warning restore CS0612

    private static Filter WorkspaceFilter(Guid workspaceId) => new() { Must = { MatchKeyword(WorkspaceKey, workspaceId.ToString()) } };

    private static Filter SourceFilter(Guid workspaceId, Guid sourceId)
    {
        var filter = WorkspaceFilter(workspaceId);
        filter.Must.Add(MatchKeyword(SourceKey, sourceId.ToString()));
        return filter;
    }

    private static string Key(Guid? id) => id?.ToString() ?? "";

    private static string[] Visible(Guid? id) => id is { } value ? ["", value.ToString()] : [""];

    private static Uri Address(string endpoint)
    {
        var text = endpoint.Trim();
        if (!Uri.TryCreate(text, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            || uri.UserInfo.Length > 0 || uri.Host.Length == 0 || uri.AbsolutePath != "/" || uri.Query.Length > 0 || uri.Fragment.Length > 0)
            throw new InvalidArgumentException("VALIDATION_FAILED", "Qdrant endpoint must be an http(s) gRPC URL such as https://qdrant.example.com:6334");
        var authority = text[(text.IndexOf("://", StringComparison.Ordinal) + 3)..].Split('/', '?', '#')[0];
        var explicitPort = authority.LastIndexOf(':') > authority.LastIndexOf(']');
        return explicitPort ? uri : new UriBuilder(uri) { Port = DefaultPort }.Uri;
    }
}
