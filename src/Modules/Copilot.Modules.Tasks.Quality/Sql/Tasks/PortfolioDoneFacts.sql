-- copilot:query PortfolioDoneFacts :many
-- copilot:no-workspace items closed in [@from, @to) in @project_ids the caller @user_id is a member of (plan 13 D31); every join keeps workspace_id.
-- done_at: last move of status_category to done; started_at: first move out of todo before it; reopens: moves out of done inside the range;
-- commitment: the first value ever set on the project's Commitment date field. Items closed now only, deleted Jira issues left out.
WITH scope AS (
    SELECT p.id AS project_id, p.workspace_id, p.key, p.name
    FROM tasks.project_members m
    JOIN tasks.projects p ON p.id = m.project_id
    WHERE m.user_id = @user_id AND m.project_id = ANY(@project_ids)
), moves AS (
    SELECT e.workspace_id, e.item_id, e.at, e.old #>> '{}' AS old_category, e.new #>> '{}' AS new_category
    FROM tasks.item_events e
    JOIN scope s ON s.workspace_id = e.workspace_id
    WHERE e.field = 'status_category'
), done AS (
    SELECT workspace_id, item_id, max(at) AS done_at FROM moves WHERE new_category = 'done' GROUP BY workspace_id, item_id
)
SELECT i.id AS item_id, s.project_id, s.key AS project_key, s.name AS project_name, i.assignee_person_id AS person_id, pe.user_id AS assignee_user_id,
       pe.display_name AS assignee_name, d.done_at,
       (SELECT min(mv.at) FROM moves mv
        WHERE mv.workspace_id = d.workspace_id AND mv.item_id = d.item_id AND mv.old_category = 'todo' AND mv.new_category <> 'todo' AND mv.at <= d.done_at) AS started_at,
       (SELECT count(*)::int FROM moves mv
        WHERE mv.workspace_id = d.workspace_id AND mv.item_id = d.item_id AND mv.old_category = 'done' AND mv.new_category <> 'done'
          AND mv.at >= @from AND mv.at < @to) AS reopens,
       (SELECT (ev.new #>> '{}')::date
        FROM tasks.item_events ev
        JOIN tasks.project_fields f ON f.workspace_id = ev.workspace_id AND ev.field = 'field:' || f.id::text
        WHERE ev.workspace_id = d.workspace_id AND ev.item_id = d.item_id AND f.project_id = s.project_id AND lower(f.name) = 'commitment'
          AND f.kind = 'date' AND jsonb_typeof(ev.new) = 'string'
        ORDER BY ev.at, ev.id
        LIMIT 1) AS commitment,
       sp.id AS sprint_id, sp.name AS sprint_name, sp.starts_on AS sprint_starts_on
FROM done d
JOIN scope s ON s.workspace_id = d.workspace_id
JOIN tasks.items i ON i.workspace_id = d.workspace_id AND i.id = d.item_id AND i.project_id = s.project_id
LEFT JOIN tasks.people pe ON pe.workspace_id = i.workspace_id AND pe.id = i.assignee_person_id
LEFT JOIN tasks.sprints sp ON sp.workspace_id = i.workspace_id AND sp.id = i.sprint_id
WHERE d.done_at >= @from AND d.done_at < @to AND i.status_category = 'done' AND i.deleted_remote_at IS NULL AND i.deleted_at IS NULL
ORDER BY d.done_at, i.id
LIMIT 20000;
