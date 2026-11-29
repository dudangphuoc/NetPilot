-- copilot:query InsertProfileSection :exec
INSERT INTO iam.workspace_profile_sections (workspace_id, ordinal, title, body) VALUES (@workspace_id, @ordinal, @title, @body);
