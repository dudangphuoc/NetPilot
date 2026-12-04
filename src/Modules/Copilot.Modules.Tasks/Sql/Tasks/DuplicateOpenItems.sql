-- copilot:query DuplicateOpenItems :scalar
-- Open items (status_category <> 'done') get fresh keys <target key>-1.. in source creation order; people are per workspace, so
-- assignee and reporter stay empty. Returns the count so the key counter continues after it.
WITH src AS (
    SELECT i.id, i.workspace_id, i.title, i.description, i.status, i.status_category, i.priority, i.due_at, i.estimate_seconds, i.story_points,
           i.labels, i.sprint_id, i.parent_id, row_number() OVER (ORDER BY i.created_at, i.id) AS n
    FROM tasks.items i
    WHERE i.workspace_id = @source_workspace_id AND i.project_id = @source_project_id AND i.status_category <> 'done' AND i.deleted_remote_at IS NULL AND i.deleted_at IS NULL
), ins AS (
    INSERT INTO tasks.items (id, workspace_id, project_id, key, title, description, status, status_category, assignee_person_id, reporter_person_id,
        priority, due_at, estimate_seconds, story_points, labels, deleted_remote_at, sprint_id, parent_id, created_at, updated_at, version)
    SELECT md5(@target_project_id::text || s.id::text)::uuid, @target_workspace_id, @target_project_id, @target_key || '-' || s.n, s.title,
           s.description, s.status, s.status_category, NULL, NULL, s.priority, s.due_at, s.estimate_seconds, s.story_points, s.labels, NULL,
           (SELECT md5(@target_project_id::text || sp.id::text)::uuid FROM tasks.sprints sp
            WHERE sp.workspace_id = s.workspace_id AND sp.id = s.sprint_id AND sp.state <> 'closed'),
           CASE WHEN s.parent_id IN (SELECT id FROM src) THEN md5(@target_project_id::text || s.parent_id::text)::uuid END,
           @now, @now, 1
    FROM src s
    RETURNING 1
)
SELECT count(*)::int FROM ins;
