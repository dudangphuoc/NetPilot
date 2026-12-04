-- copilot:query DuplicateSprints :exec
-- Only iterations that are not closed come along; items of a closed one land without an iteration.
INSERT INTO tasks.sprints (id, workspace_id, project_id, name, starts_on, ends_on, state, closed_at, created_at, updated_at, field_id, duration_days)
SELECT md5(@target_project_id::text || s.id::text)::uuid, @target_workspace_id, @target_project_id, s.name, s.starts_on, s.ends_on, s.state, NULL,
       @now, @now, CASE WHEN s.field_id IS NULL THEN NULL ELSE md5(@target_project_id::text || s.field_id::text)::uuid END, s.duration_days
FROM tasks.sprints s
WHERE s.workspace_id = @source_workspace_id AND s.project_id = @source_project_id AND s.state <> 'closed';
