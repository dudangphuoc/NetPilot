-- copilot:query GlobalSyncNow :scalar
-- copilot:no-workspace "Sync now": every repo of the workspaces bound to the connection becomes due; the worker picks them up within seconds.
WITH due AS (
    UPDATE tasks_github.repos r SET next_sync_at = @now
    FROM tasks_github.project_bindings b
    WHERE b.workspace_id = r.workspace_id AND b.global_connection_id = @global_connection_id
    RETURNING r.id)
SELECT count(*)::int FROM due;
