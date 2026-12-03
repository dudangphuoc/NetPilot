-- copilot:query ProjectListMembers :many
-- copilot:no-workspace members of one project; the caller passed ProjectAccess first. Emails and names come from ProjectListUsers.
SELECT user_id, role, added_at FROM tasks.project_members WHERE project_id = @project_id
ORDER BY array_position(ARRAY['owner', 'admin', 'write', 'read'], role), added_at, user_id
LIMIT 1000;
