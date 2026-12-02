-- copilot:query ContextSetSettings :exec
-- copilot:no-workspace instance-wide context settings (single row id = 1)
UPDATE knowledge.context_settings
SET shared_tokens = @shared_tokens, workspace_tokens = @workspace_tokens, personal_tokens = @personal_tokens, mcp_tokens = @mcp_tokens,
    summary_tokens = @summary_tokens, stale_days = @stale_days, keep_versions = @keep_versions
WHERE id = 1;
