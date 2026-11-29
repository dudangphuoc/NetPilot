-- copilot:query UpdateDraft :exec
UPDATE agents.definitions SET name = @name, description = @description, spec = @spec::jsonb, updated_at = @now
WHERE workspace_id = @workspace_id AND key = @key AND state = 'draft';
