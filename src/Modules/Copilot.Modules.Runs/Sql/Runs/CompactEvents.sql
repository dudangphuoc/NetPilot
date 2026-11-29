-- copilot:query CompactEvents :scalar
-- Merges each unbroken run of deltas of one message into its last row (seq kept, text joined); rows in between other
-- events stay apart, so replay order is unchanged. Returns the number of rows removed. Idempotent.
WITH d AS (
    SELECT seq, type, payload->>'message_id' AS mid, payload->>'delta' AS delta,
           seq - row_number() OVER (PARTITION BY type, payload->>'message_id' ORDER BY seq) AS grp
    FROM runs.events WHERE run_id = @run_id AND type IN ('TextDelta', 'ReasoningDelta')
), g AS (
    SELECT type, mid, grp, max(seq) AS last_seq, string_agg(coalesce(delta, ''), '' ORDER BY seq) AS text
    FROM d GROUP BY type, mid, grp HAVING count(*) > 1
), gone AS (
    DELETE FROM runs.events e USING d JOIN g USING (type, mid, grp)
    WHERE e.run_id = @run_id AND e.seq = d.seq AND d.seq < g.last_seq
    RETURNING 1
), merged AS (
    UPDATE runs.events e SET payload = jsonb_set(e.payload, '{delta}', to_jsonb(g.text))
    FROM g WHERE e.run_id = @run_id AND e.seq = g.last_seq
    RETURNING 1
)
SELECT count(*) FROM gone;
