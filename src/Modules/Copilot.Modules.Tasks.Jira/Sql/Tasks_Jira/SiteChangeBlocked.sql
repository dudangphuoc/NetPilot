-- copilot:query SiteChangeBlocked :scalar
-- True when the connection already mirrors Jira issues, or a sync run holds its lease (it may be linking issues of the stored site).
SELECT EXISTS (SELECT 1 FROM tasks_jira.links l WHERE l.workspace_id = @workspace_id AND l.connection_id = @id)
    OR EXISTS (SELECT 1 FROM tasks_jira.connections c
               WHERE c.workspace_id = @workspace_id AND c.id = @id AND c.lease_id IS NOT NULL AND c.locked_at >= @now - interval '10 minutes');
