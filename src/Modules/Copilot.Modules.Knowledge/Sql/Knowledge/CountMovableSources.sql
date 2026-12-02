-- copilot:query CountMovableSources :scalar
SELECT count(*)::int FROM knowledge.sources WHERE workspace_id = @workspace_id AND deleted_at IS NULL AND status = 'ready' AND NOT instance_wide;
