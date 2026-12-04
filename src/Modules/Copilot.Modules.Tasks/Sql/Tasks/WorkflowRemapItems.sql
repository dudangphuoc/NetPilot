-- copilot:query WorkflowRemapItems :exec
-- Renamed, recategorised or removed statuses: items carrying an old name (case-insensitive) take the new name and category.
UPDATE tasks.items i SET status = m.new_name, status_category = m.new_category, updated_at = @now, version = i.version + 1
FROM unnest(@old_names::text[], @new_names::text[], @new_categories::text[]) AS m(old_name, new_name, new_category)
WHERE i.workspace_id = @workspace_id AND i.project_id = @project_id AND lower(i.status) = lower(m.old_name);
