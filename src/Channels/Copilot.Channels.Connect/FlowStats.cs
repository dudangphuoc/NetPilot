using System.Globalization;
using Copilot.Data;
using Npgsql;
using V1 = Copilot.Contracts.V1;

namespace Copilot.Channels.Connect;

/// <summary>Counters for the data-flow view, read across schemas for instance admins: run queue, runs, model calls and
/// tokens, tool calls by the service behind them, knowledge (sources, chunks, graph) and files.</summary>
public sealed class FlowStats(DataSources data)
{
    private const string Sql = """
        SELECT 'queue:queued', count(*), '' FROM runs.queue WHERE state = 'queued'
        UNION ALL SELECT 'queue:taken', count(*), '' FROM runs.queue WHERE state = 'taken'
        UNION ALL SELECT 'runs:started', count(*), '' FROM runs.runs WHERE created_at > now() - make_interval(mins => @m)
        UNION ALL SELECT 'runs:' || status, count(*), '' FROM runs.runs WHERE status IN ('running', 'suspended') GROUP BY status
        UNION ALL SELECT 'model', count(*), coalesce(sum((payload->>'input_tokens')::bigint + (payload->>'output_tokens')::bigint), 0)::text
            FROM runs.events WHERE type = 'StepFinished' AND at > now() - make_interval(mins => @m)
        UNION ALL SELECT 'tool:' || CASE
                WHEN payload->>'tool' LIKE 'file\_%' OR payload->>'tool' LIKE 'report\_%' OR payload->>'tool' LIKE 'chart\_%' THEN 'sandbox'
                WHEN payload->>'tool' LIKE 'vision\_%' THEN 'vision'
                WHEN payload->>'tool' LIKE 'knowledge\_%' THEN 'knowledge'
                WHEN payload->>'tool' IN ('tool_search', 'tool_load') THEN 'catalog'
                WHEN payload->>'tool' LIKE '%\_\_%' THEN 'mcp'
                ELSE 'host' END, count(*), string_agg(DISTINCT payload->>'tool', ', ')
            FROM runs.events WHERE type = 'ToolCallStarted' AND at > now() - make_interval(mins => @m) GROUP BY 1
        UNION ALL SELECT 'approvals:pending', count(*), '' FROM runs.approvals WHERE status = 'pending'
        UNION ALL SELECT 'knowledge:' || status, count(*), '' FROM knowledge.sources WHERE deleted_at IS NULL GROUP BY status
        UNION ALL SELECT 'store:chunks', count(*), '' FROM knowledge.chunks
        UNION ALL SELECT 'store:files', count(*), coalesce(sum(size_bytes), 0)::text FROM files.files WHERE deleted_at IS NULL
        UNION ALL SELECT 'store:events', count(*), '' FROM runs.events WHERE at > now() - make_interval(mins => @m)
        """;

    public async Task<V1.GetFlowStatsResponse> ReadAsync(int minutes, CancellationToken ct)
    {
        var m = Math.Clamp(minutes > 0 ? minutes : 15, 1, 1440);
        var response = new V1.GetFlowStatsResponse { Minutes = m };
        await using (var conn = await data.Read.OpenConnectionAsync(ct))
        await using (var cmd = new NpgsqlCommand(Sql, conn))
        {
            cmd.Parameters.AddWithValue("m", m);
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
                response.Counters.Add(new V1.FlowCounter { Key = reader.GetString(0), Value = reader.GetInt64(1), Detail = reader.IsDBNull(2) ? "" : reader.GetString(2) });
        }
        response.Counters.Add(await GraphAsync(ct));
        return response;
    }

    private async Task<V1.FlowCounter> GraphAsync(CancellationToken ct)
    {
        var entities = 0L;
        var relations = 0L;
        await using var conn = await data.Graph.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand("SELECT (SELECT count(*) FROM kgraph.\"Entity\"), (SELECT count(*) FROM kgraph.\"REL\")", conn);
        try
        {
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            if (await reader.ReadAsync(ct)) (entities, relations) = (reader.GetInt64(0), reader.GetInt64(1));
        }
        catch (PostgresException) { }
        return new V1.FlowCounter { Key = "store:graph", Value = entities, Detail = relations.ToString(CultureInfo.InvariantCulture) };
    }
}
