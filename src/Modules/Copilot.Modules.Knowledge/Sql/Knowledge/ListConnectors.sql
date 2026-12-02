-- copilot:query ListConnectors :many
-- Connectors the caller may see (C-55 D8): workspace ones with knowledge.manage, instance ones for instance admins, private ones of the caller.
SELECT c.id, c.workspace_id, c.kind, c.scope, c.name, c.config::text AS config, c.secret, c.key_version, c.secret_hint, c.cron, c.timezone, c.enabled,
       c.keep_deleted, c.max_documents, c.owner_user_id, c.created_by, c.next_run_at, c.run_requested_at, c.locked_at, c.lease_id, c.cursor,
       c.created_at, c.updated_at,
       CASE WHEN c.target = 'context'
            THEN (SELECT count(*) FROM knowledge.context_items i WHERE i.connector_id = c.id AND i.deleted_at IS NULL)
            ELSE (SELECT count(*) FROM knowledge.sources s WHERE s.workspace_id = c.workspace_id AND s.connector_id = c.id AND s.deleted_at IS NULL)
       END::int AS documents, c.target, c.context_pack_id
FROM knowledge.connectors c
WHERE c.workspace_id = @workspace_id AND c.deleted_at IS NULL
  AND ((c.scope = 'workspace' AND @can_manage) OR (c.scope = 'instance' AND @is_admin) OR (c.scope = 'private' AND c.owner_user_id = @user_id))
ORDER BY c.created_at, c.id;
