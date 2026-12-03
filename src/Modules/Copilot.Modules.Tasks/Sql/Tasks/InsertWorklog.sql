-- copilot:query InsertWorklog :scalar
-- Append-only; same duplicate rule as InsertComment. Returns the number inserted.
WITH inserted AS (
    INSERT INTO tasks.item_worklogs (id, item_id, workspace_id, person_id, seconds, started_at, source, external_id, note)
    SELECT @id, @item_id, @workspace_id, @person_id, @seconds, @started_at, @source, @external_id, @note
    WHERE @external_id::text IS NULL OR NOT EXISTS (
        SELECT 1 FROM tasks.item_worklogs
        WHERE workspace_id = @workspace_id AND source = 'copilot' AND external_id = @source || ':' || @external_id::text)
    ON CONFLICT DO NOTHING
    RETURNING 1)
SELECT count(*)::int FROM inserted;
