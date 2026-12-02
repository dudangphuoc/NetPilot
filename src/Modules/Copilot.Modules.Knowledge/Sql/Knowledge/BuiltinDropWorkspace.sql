-- copilot:query BuiltinDropWorkspace :exec
-- Builtin store after a workspace moved away: its chunks go, instance-wide chunks stay (C-48, C-54).
DELETE FROM knowledge.chunk_vectors WHERE workspace_id = @workspace_id AND NOT instance_wide;
