-- copilot:query SetLinkJiraStatus :scalar
-- D29: the Jira status lives on the link only. jira_status_at moves only when the name or the category changes, to the Jira
-- "updated" time of the first read that saw the new value (right-hand sides read the old row).
-- Returns true when a known status name changed (fires the jira_status_changed workflow); false on the first status seen.
UPDATE tasks_jira.links l
SET jira_status_at = CASE WHEN l.jira_status = @status AND l.jira_status_category = @category THEN l.jira_status_at ELSE @at END,
    jira_status = @status, jira_status_category = @category
FROM (SELECT id, jira_status AS old_status FROM tasks_jira.links WHERE workspace_id = @workspace_id AND id = @id) o
WHERE l.workspace_id = @workspace_id AND l.id = @id AND o.id = l.id
RETURNING coalesce(o.old_status, '') <> '' AND o.old_status IS DISTINCT FROM @status;
