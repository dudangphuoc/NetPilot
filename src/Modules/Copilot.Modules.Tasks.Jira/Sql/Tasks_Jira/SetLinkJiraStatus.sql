-- copilot:query SetLinkJiraStatus :exec
-- D29: the Jira status lives on the link only. jira_status_at moves only when the name or the category changes, to the Jira
-- "updated" time of the first read that saw the new value (right-hand sides read the old row).
UPDATE tasks_jira.links
SET jira_status_at = CASE WHEN jira_status = @status AND jira_status_category = @category THEN jira_status_at ELSE @at END,
    jira_status = @status, jira_status_category = @category
WHERE workspace_id = @workspace_id AND id = @id;
