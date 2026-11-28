-- copilot:query TransferConnection :exec
-- copilot:no-workspace by id after ConnectionAccess checked both the current and the new owner (C-49)
UPDATE llm.connections SET owner_kind = @owner_kind, workspace_id = @workspace_id, user_id = @user_id
WHERE id = @id AND deleted_at IS NULL;
