-- copilot:query BuiltinCount :scalar
-- Builtin store: chunks of the workspace that move with it (instance-wide chunks always stay here).
SELECT count(*) FROM knowledge.chunk_vectors WHERE workspace_id = @workspace_id AND NOT instance_wide;
