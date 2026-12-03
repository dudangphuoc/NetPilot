-- copilot:query InsertComment :scalar
-- Append-only. An entry imported from another system (@source + @external_id) is skipped when it is already stored, either as that system's
-- entry or as a Copilot entry pushed there (Copilot entries pushed to system S carry external_id 'S:<id>'). Returns the number inserted.
WITH inserted AS (
    INSERT INTO tasks.item_comments (id, item_id, workspace_id, author_person_id, author_user_id, body, source, external_id, at)
    SELECT @id, @item_id, @workspace_id, @author_person_id, @author_user_id::uuid, @body, @source, @external_id, @at
    WHERE @external_id::text IS NULL OR NOT EXISTS (
        SELECT 1 FROM tasks.item_comments
        WHERE workspace_id = @workspace_id AND source = 'copilot' AND external_id = @source || ':' || @external_id::text)
    ON CONFLICT DO NOTHING
    RETURNING 1)
SELECT count(*)::int FROM inserted;
