-- copilot:query ListReleaseDocuments :many
SELECT id, release_id, kind, body, draft_source::text AS draft_source, updated_by, updated_at
FROM tasks_history.release_documents
WHERE workspace_id = @workspace_id AND release_id = @release_id
ORDER BY CASE kind WHEN 'changes' THEN 0 WHEN 'user_guide' THEN 1 ELSE 2 END;
