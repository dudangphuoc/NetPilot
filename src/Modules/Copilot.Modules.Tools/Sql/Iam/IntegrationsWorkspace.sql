-- copilot:query IntegrationsWorkspace :scalar
-- copilot:no-workspace the hidden workspace (kind 'integrations') that owns global MCP servers (plan 13 D17).
SELECT id FROM iam.workspaces WHERE kind = 'integrations' ORDER BY created_at, id LIMIT 1;
