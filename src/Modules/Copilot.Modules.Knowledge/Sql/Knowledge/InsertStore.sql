-- copilot:query InsertStore :exec
INSERT INTO knowledge.stores (id, workspace_id, kind, name, endpoint, collection, secret, key_version, secret_hint, is_default, created_by, created_at, updated_at)
VALUES (@id, @workspace_id::uuid, @kind, @name, @endpoint, @collection, @secret::bytea, @key_version::int, @secret_hint, @is_default, @created_by, @now, @now);
