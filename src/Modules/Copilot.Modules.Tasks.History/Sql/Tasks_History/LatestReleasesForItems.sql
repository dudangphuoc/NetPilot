-- copilot:query LatestReleasesForItems :many
-- Per task of @item_ids: the newest release (published first) of the project whose item_refs hold it.
SELECT DISTINCT ON (ref.item_id) ref.item_id, r.version, r.title, r.status, r.published_at
FROM tasks_history.releases r
CROSS JOIN LATERAL (SELECT (e ->> 'item_id')::uuid AS item_id FROM jsonb_array_elements(r.item_refs) e WHERE e ? 'item_id') ref
WHERE r.workspace_id = @workspace_id AND r.project_id = @project_id AND ref.item_id = ANY(@item_ids::uuid[])
ORDER BY ref.item_id, (r.status = 'published') DESC, r.published_at DESC NULLS LAST, r.updated_at DESC;
