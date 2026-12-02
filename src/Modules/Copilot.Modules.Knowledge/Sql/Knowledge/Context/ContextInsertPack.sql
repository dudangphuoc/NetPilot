-- copilot:query ContextInsertPack :exec
-- A new context pack (C-56 D3): shared has no workspace_id, personal has owner_user_id.
INSERT INTO knowledge.context_packs (id, layer, workspace_id, owner_user_id, name, title, description, auto_inject, mcp_server, version, created_by, created_at, updated_at)
VALUES (@id, @layer, @workspace_id, @owner_user_id, @name, @title, @description, @auto_inject, @mcp_server, 1, @created_by, @now, @now);
