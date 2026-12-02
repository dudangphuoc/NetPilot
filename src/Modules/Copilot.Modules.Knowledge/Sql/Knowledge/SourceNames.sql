-- copilot:query SourceNames :many
-- Names of live sources a hit may come from: the workspace's own or instance-wide ones; anything else is dropped.
SELECT id, name FROM knowledge.sources
WHERE id = ANY(@ids::uuid[]) AND deleted_at IS NULL AND (workspace_id = @workspace_id OR instance_wide);
