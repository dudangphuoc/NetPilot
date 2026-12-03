-- copilot:query PortfolioItems :many
-- copilot:no-workspace items across @project_ids the caller @user_id is a member of (plan 13 D30); joins stay inside the item's workspace_id.
-- health is the item's Health option; writable = caller role write or higher. Empty @status/@health and null bounds mean no filter.
SELECT i.id, i.project_id, p.key AS project_key, i.key, i.title, i.status, i.status_category, pe.user_id AS assignee_user_id,
       pe.display_name AS assignee_name, i.due_at, coalesce(h.name, '') AS health, i.updated_at, m.role IN ('owner', 'admin', 'write') AS writable
FROM tasks.project_members m
JOIN tasks.projects p ON p.id = m.project_id
JOIN tasks.items i ON i.workspace_id = p.workspace_id AND i.project_id = p.id
LEFT JOIN tasks.people pe ON pe.workspace_id = i.workspace_id AND pe.id = i.assignee_person_id
LEFT JOIN LATERAL (SELECT o.name
                   FROM tasks.project_fields f
                   JOIN tasks.item_field_values v ON v.workspace_id = f.workspace_id AND v.field_id = f.id AND v.item_id = i.id
                   JOIN tasks.field_options o ON o.workspace_id = v.workspace_id AND o.id = v.option_id
                   WHERE f.workspace_id = i.workspace_id AND f.project_id = i.project_id AND lower(f.name) = 'health' AND f.kind = 'single_select'
                   LIMIT 1) h ON true
WHERE m.user_id = @user_id AND m.project_id = ANY(@project_ids) AND i.deleted_remote_at IS NULL
  AND (@assignee_user_id::uuid IS NULL OR pe.user_id = @assignee_user_id::uuid)
  AND (@status = '' OR i.status = @status OR i.status_category = @status)
  AND (@health = '' OR lower(h.name) = lower(@health))
  AND (@due_before::timestamptz IS NULL OR i.due_at < @due_before::timestamptz)
  AND (@due_after::timestamptz IS NULL OR i.due_at >= @due_after::timestamptz)
ORDER BY i.updated_at DESC, i.id DESC
LIMIT 2000;
