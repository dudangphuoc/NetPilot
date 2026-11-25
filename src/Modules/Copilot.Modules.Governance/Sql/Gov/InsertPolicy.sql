-- copilot:query InsertPolicy :exec
INSERT INTO gov.policies (id, workspace_id, version, yaml, created_by, created_at) VALUES (@id, @workspace_id, @version, @yaml, @created_by, @now);
