-- copilot:query ListProjectItems :many
-- One query for every view layout (plan 11 D17). Filter, sort, group key and roadmap dates come from parameters, never from built SQL.
-- @group_kind: none | status | option | iteration | assignee; status and option keys are field option ids. @field_* arrays are
-- (group, lower name, lower value) triples: every group must match, any triple inside a group may match.
SELECT i.id, i.workspace_id, i.project_id, i.key, i.title, i.description, i.status, i.status_category, i.assignee_person_id, i.reporter_person_id,
       i.priority, i.due_at, i.estimate_seconds, i.story_points, i.labels, i.deleted_remote_at, i.created_at, i.updated_at, i.version, i.sprint_id,
       CASE @group_kind::text
           WHEN 'status' THEN (SELECT o.id::text FROM tasks.field_options o
                               WHERE o.workspace_id = i.workspace_id AND o.field_id = @group_field_id::uuid AND lower(o.name) = lower(i.status) LIMIT 1)
           WHEN 'option' THEN (SELECT v.option_id::text FROM tasks.item_field_values v
                               WHERE v.workspace_id = i.workspace_id AND v.item_id = i.id AND v.field_id = @group_field_id::uuid)
           WHEN 'iteration' THEN i.sprint_id::text
           WHEN 'assignee' THEN i.assignee_person_id::text
       END AS group_key,
       CASE @group_kind::text WHEN 'iteration' THEN s.name WHEN 'assignee' THEN pe.display_name END AS group_name,
       CASE WHEN @roadmap_iteration::boolean THEN s.starts_on
            ELSE (SELECT v.date_value FROM tasks.item_field_values v
                  WHERE v.workspace_id = i.workspace_id AND v.item_id = i.id AND v.field_id = @start_field_id::uuid) END AS start_on,
       CASE WHEN @roadmap_iteration::boolean THEN s.ends_on
            ELSE (SELECT v.date_value FROM tasks.item_field_values v
                  WHERE v.workspace_id = i.workspace_id AND v.item_id = i.id AND v.field_id = @target_field_id::uuid) END AS target_on
FROM tasks.items i
LEFT JOIN tasks.sprints s ON s.workspace_id = i.workspace_id AND s.id = i.sprint_id
LEFT JOIN tasks.people pe ON pe.workspace_id = i.workspace_id AND pe.id = i.assignee_person_id
WHERE i.workspace_id = @workspace_id AND i.project_id = @project_id
  AND (cardinality(@statuses::text[]) = 0 OR lower(i.status) = ANY (@statuses::text[]))
  AND (@closed::boolean IS NULL OR (i.status_category = 'done') = @closed::boolean)
  AND (cardinality(@labels::text[]) = 0 OR EXISTS (SELECT 1 FROM unnest(i.labels) l WHERE lower(l) = ANY (@labels::text[])))
  AND (NOT @assignee_filter::boolean OR (pe.id IS NOT NULL AND ((@me::boolean AND pe.user_id = @user_id::uuid)
       OR lower(pe.display_name) = ANY (@assignees::text[]) OR lower(pe.email) = ANY (@assignees::text[])
       OR lower(pe.github_login) = ANY (@assignees::text[]))))
  AND (NOT @iteration_filter::boolean OR (s.id IS NOT NULL AND ((@current_iteration::boolean AND @today::date BETWEEN s.starts_on AND s.ends_on)
       OR lower(s.name) = ANY (@iterations::text[]))))
  AND NOT EXISTS (SELECT 1 FROM unnest(@terms::text[]) t WHERE strpos(lower(i.title), t) = 0 AND strpos(lower(i.key), t) = 0)
  AND NOT EXISTS (SELECT 1 FROM unnest(@field_groups::int[]) g WHERE NOT EXISTS (
        SELECT 1 FROM unnest(@field_groups::int[], @field_names::text[], @field_values::text[]) AS f (grp, name, value)
        JOIN tasks.project_fields pf ON pf.workspace_id = i.workspace_id AND pf.project_id = i.project_id AND lower(pf.name) = f.name
        JOIN tasks.item_field_values v ON v.workspace_id = i.workspace_id AND v.item_id = i.id AND v.field_id = pf.id
        LEFT JOIN tasks.field_options o ON o.workspace_id = v.workspace_id AND o.id = v.option_id
        WHERE f.grp = g AND lower(coalesce(o.name, v.text_value, trim_scale(v.number_value)::text, v.date_value::text)) = f.value))
ORDER BY
    CASE WHEN NOT @desc::boolean AND @sort::text = 'title' THEN lower(i.title) END,
    CASE WHEN @desc::boolean AND @sort::text = 'title' THEN lower(i.title) END DESC,
    CASE WHEN NOT @desc::boolean AND @sort::text = 'key' THEN i.key END,
    CASE WHEN @desc::boolean AND @sort::text = 'key' THEN i.key END DESC,
    CASE WHEN NOT @desc::boolean AND @sort::text = 'updated' THEN i.updated_at END,
    CASE WHEN @desc::boolean AND @sort::text = 'updated' THEN i.updated_at END DESC,
    CASE WHEN @desc::boolean THEN i.id END DESC,
    i.id
LIMIT @limit OFFSET @offset;
