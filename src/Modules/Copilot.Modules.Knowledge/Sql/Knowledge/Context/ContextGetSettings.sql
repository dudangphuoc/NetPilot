-- copilot:query ContextGetSettings :one
-- copilot:no-workspace instance-wide context settings (single row id = 1)
SELECT shared_tokens, workspace_tokens, personal_tokens, mcp_tokens, summary_tokens, stale_days, keep_versions
FROM knowledge.context_settings
WHERE id = 1;
