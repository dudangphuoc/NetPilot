-- copilot:query SearchEntries :many
-- Full text over kind + body with the 'simple' configuration (no stemming: Vietnamese and English alike), best rank first.
SELECT e.id, e.project_id, e.item_id, e.kind, e.ref::text AS ref, e.body, e.author_person_id, e.author_user_id, e.at, e.editable, e.revision, e.updated_at
FROM tasks_history.entries e
WHERE e.workspace_id = @workspace_id
  AND (@project_id::uuid IS NULL OR e.project_id = @project_id)
  AND e.search @@ websearch_to_tsquery('simple'::regconfig, @query)
ORDER BY ts_rank(e.search, websearch_to_tsquery('simple'::regconfig, @query)) DESC, e.at DESC, e.id DESC
LIMIT @limit;
