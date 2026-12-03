-- copilot:query ListRepos :many
-- Each repo with the outcome of its newest reconciliation run.
SELECT r.id, r.installation_id, r.owner, r.name, r.allowed_methods, r.next_sync_at, r.updated_at, s.status AS last_status, s.error AS last_error,
       s.finished_at AS last_synced_at
FROM tasks_github.repos r
LEFT JOIN LATERAL (SELECT status, error, finished_at FROM tasks_github.sync_runs
                   WHERE workspace_id = r.workspace_id AND repo_id = r.id ORDER BY started_at DESC LIMIT 1) s ON true
WHERE r.workspace_id = @workspace_id
ORDER BY lower(r.owner), lower(r.name);
