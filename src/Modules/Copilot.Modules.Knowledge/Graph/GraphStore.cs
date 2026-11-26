using System.Text.Json;
using System.Text.Json.Nodes;
using Copilot.Data;
using Npgsql;
using NpgsqlTypes;

namespace Copilot.Modules.Knowledge.Graph;

/// <summary>Apache AGE graph "kgraph" (C-31): (:Entity {ws, key, name, type})-[:REL {type, source}]->(:Entity);
/// Cypher via ag_catalog.cypher with an agtype parameter map, returning scalars.</summary>
public sealed class GraphStore(DataSources data)
{
    public static string KeyOf(string name) => string.Join(' ', name.ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries));

    public async Task<int> MergeAsync(Guid workspaceId, IEnumerable<GraphEntity> entities, IEnumerable<GraphRelation> relations, CancellationToken ct)
    {
        await using var conn = await data.Graph.OpenConnectionAsync(ct);
        foreach (var e in entities)
            await RunAsync(conn, "MERGE (e:Entity {ws: $ws, key: $key}) SET e.name = $name, e.type = $type RETURN e.key",
                new JsonObject { ["ws"] = workspaceId.ToString(), ["key"] = e.Key, ["name"] = e.Name, ["type"] = e.Type }, 1, ct);
        var count = 0;
        foreach (var r in relations)
        {
            var rows = await RunAsync(conn, """
                MATCH (a:Entity {ws: $ws, key: $from}), (b:Entity {ws: $ws, key: $to})
                MERGE (a)-[r:REL {type: $type, source: $source}]->(b) RETURN r.type
                """, new JsonObject { ["ws"] = workspaceId.ToString(), ["from"] = r.From, ["to"] = r.To, ["type"] = r.Type, ["source"] = r.SourceId.ToString() }, 1, ct);
            count += rows.Count;
        }
        return count;
    }

    public async Task DeleteSourceAsync(Guid workspaceId, Guid sourceId, CancellationToken ct)
    {
        await using var conn = await data.Graph.OpenConnectionAsync(ct);
        var p = new JsonObject { ["ws"] = workspaceId.ToString(), ["source"] = sourceId.ToString() };
        await RunAsync(conn, "MATCH (:Entity {ws: $ws})-[r:REL {source: $source}]->() DELETE r RETURN 1", p, 1, ct);
        await RunAsync(conn, "MATCH (e:Entity {ws: $ws}) OPTIONAL MATCH (e)-[r]-() WITH e, count(r) AS c WHERE c = 0 DELETE e RETURN 1", new JsonObject { ["ws"] = workspaceId.ToString() }, 1, ct);
    }

    public async Task<List<string[]>> EdgesAsync(Guid workspaceId, int limit, CancellationToken ct)
    {
        await using var conn = await data.Graph.OpenConnectionAsync(ct);
        var cypher = "MATCH (a:Entity {ws: $ws})-[r:REL]->(b:Entity) RETURN a.key, a.name, a.type, r.type, b.key, b.name, b.type, r.source LIMIT "
            + Math.Clamp(limit, 1, 2000).ToString(System.Globalization.CultureInfo.InvariantCulture);
        return await RunAsync(conn, cypher, new JsonObject { ["ws"] = workspaceId.ToString() }, 8, ct);
    }

    public async Task<List<string[]>> NeighborsAsync(Guid workspaceId, IReadOnlyCollection<string> terms, CancellationToken ct)
    {
        var result = new List<string[]>();
        await using var conn = await data.Graph.OpenConnectionAsync(ct);
        foreach (var term in terms.Where(t => t.Length >= 3).Distinct().Take(6))
            result.AddRange(await RunAsync(conn, """
                MATCH (a:Entity {ws: $ws})-[r:REL]-(b:Entity) WHERE a.key CONTAINS $term RETURN a.name, r.type, b.name LIMIT 12
                """, new JsonObject { ["ws"] = workspaceId.ToString(), ["term"] = term }, 3, ct));
        return [.. result.DistinctBy(r => string.Join('|', r)).Take(30)];
    }

    public async Task<(int Entities, int Relations)> CountsAsync(Guid workspaceId, CancellationToken ct)
    {
        await using var conn = await data.Graph.OpenConnectionAsync(ct);
        var ws = new JsonObject { ["ws"] = workspaceId.ToString() };
        var e = await RunAsync(conn, "MATCH (e:Entity {ws: $ws}) RETURN count(e)", ws, 1, ct);
        var r = await RunAsync(conn, "MATCH (:Entity {ws: $ws})-[r:REL]->() RETURN count(r)", new JsonObject { ["ws"] = workspaceId.ToString() }, 1, ct);
        return (int.Parse(e.FirstOrDefault()?[0] ?? "0", System.Globalization.CultureInfo.InvariantCulture),
            int.Parse(r.FirstOrDefault()?[0] ?? "0", System.Globalization.CultureInfo.InvariantCulture));
    }

    private static async Task<List<string[]>> RunAsync(NpgsqlConnection conn, string cypher, JsonObject parameters, int columns, CancellationToken ct)
    {
        var cols = string.Join(", ", Enumerable.Range(0, columns).Select(i => $"c{i} ag_catalog.agtype"));
        var select = string.Join(", ", Enumerable.Range(0, columns).Select(i => $"c{i}::text"));
        await using var cmd = new NpgsqlCommand($"SELECT {select} FROM ag_catalog.cypher('kgraph', $cy${cypher}$cy$, @params) AS ({cols})", conn);
        cmd.Parameters.Add(new NpgsqlParameter("params", NpgsqlDbType.Unknown) { Value = parameters.ToJsonString() });
        var rows = new List<string[]>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct)) rows.Add([.. Enumerable.Range(0, columns).Select(i => Scalar(reader.IsDBNull(i) ? "" : reader.GetString(i)))]);
        return rows;
    }

    private static string Scalar(string agtype)
    {
        if (agtype.Length == 0 || agtype[0] != '"') return agtype;
        try { return JsonSerializer.Deserialize(agtype, KnowledgeJson.Default.String) ?? ""; }
        catch (JsonException) { return agtype.Trim('"'); }
    }
}
