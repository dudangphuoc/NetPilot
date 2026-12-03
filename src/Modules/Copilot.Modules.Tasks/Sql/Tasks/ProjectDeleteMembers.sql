-- copilot:query ProjectDeleteMembers :exec
-- copilot:no-workspace a deleted project keeps no member, so nobody reaches it again (its hidden workspace is soft-deleted too).
DELETE FROM tasks.project_members WHERE project_id = @project_id;
