-- copilot:query PolicyAt :one
-- A workspace's policy pack at a version pinned by an environment (C-33).
SELECT version, yaml, created_at FROM gov.policies WHERE workspace_id = @workspace_id AND version = @version;
