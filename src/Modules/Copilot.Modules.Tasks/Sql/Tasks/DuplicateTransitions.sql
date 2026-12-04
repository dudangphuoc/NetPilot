-- copilot:query DuplicateTransitions :exec
-- Option ids move to the copies the same way as DuplicateFieldOptions.
INSERT INTO tasks.status_transitions (workspace_id, project_id, from_option_id, to_option_id)
SELECT @target_workspace_id, @target_project_id, md5(@target_project_id::text || t.from_option_id::text)::uuid,
       md5(@target_project_id::text || t.to_option_id::text)::uuid
FROM tasks.status_transitions t
WHERE t.workspace_id = @source_workspace_id AND t.project_id = @source_project_id
ON CONFLICT DO NOTHING;
