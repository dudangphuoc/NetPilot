-- copilot:query ContextLockPackScope :exec
-- copilot:no-workspace transaction lock on one (layer, workspace, owner) so pack names stay unique and the 100-pack limit holds
SELECT pg_advisory_xact_lock(1263, hashtext(@layer || ':' || coalesce(@workspace_id::text, '') || ':' || coalesce(@owner_user_id::text, '')));
