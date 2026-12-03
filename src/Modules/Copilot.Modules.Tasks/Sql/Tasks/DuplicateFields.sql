-- copilot:query DuplicateFields :exec
-- A copy of a source row gets id md5(target project id || source id)::uuid, so later copies find the new id without a lookup table
-- (DuplicateIds mirrors the formula in C#).
INSERT INTO tasks.project_fields (id, workspace_id, project_id, name, kind, position, settings, created_at, updated_at)
SELECT md5(@target_project_id::text || f.id::text)::uuid, @target_workspace_id, @target_project_id, f.name, f.kind, f.position, f.settings, @now, @now
FROM tasks.project_fields f
WHERE f.workspace_id = @source_workspace_id AND f.project_id = @source_project_id;
