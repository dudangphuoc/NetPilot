-- copilot:query EnsureVectorStore :exec
-- copilot:no-workspace external Postgres store (C-54): creates the vector extension, the store schema (@schema, also first on
-- the connection's search_path) and chunk_vectors laid out like the builtin store (32 hash partitions by workspace, HNSW).
-- Runs in a transaction; an advisory lock keeps two nodes from creating the same schema at once.
SELECT set_config('copilot.store_schema', @schema, true);
CREATE EXTENSION IF NOT EXISTS vector;
DO $ensure$
DECLARE
  s text := current_setting('copilot.store_schema');
BEGIN
  PERFORM pg_advisory_xact_lock(hashtextextended('copilot.store:' || s, 0));
  EXECUTE format('CREATE SCHEMA IF NOT EXISTS %I', s);
  IF to_regclass(format('%I.chunk_vectors', s)) IS NOT NULL THEN
    RETURN;
  END IF;
  EXECUTE format('CREATE TABLE %I.chunk_vectors (
      id uuid NOT NULL, source_id uuid NOT NULL, workspace_id uuid NOT NULL, thread_id uuid, owner_user_id uuid,
      instance_wide boolean NOT NULL DEFAULT false, ordinal integer NOT NULL, text text NOT NULL, text_hash text NOT NULL,
      embedding halfvec(1024) NOT NULL, created_at timestamptz NOT NULL, PRIMARY KEY (workspace_id, id)
    ) PARTITION BY HASH (workspace_id)', s);
  FOR i IN 0..31 LOOP
    EXECUTE format('CREATE TABLE %I.%I PARTITION OF %I.chunk_vectors FOR VALUES WITH (MODULUS 32, REMAINDER %s)',
                   s, 'chunk_vectors_p' || lpad(i::text, 2, '0'), s, i);
  END LOOP;
  EXECUTE format('CREATE INDEX chunk_vectors_embedding ON %I.chunk_vectors USING hnsw (embedding halfvec_cosine_ops)', s);
  EXECUTE format('CREATE INDEX chunk_vectors_source ON %I.chunk_vectors (workspace_id, source_id, ordinal)', s);
  EXECUTE format('CREATE INDEX chunk_vectors_scope ON %I.chunk_vectors (workspace_id, owner_user_id, thread_id)', s);
END $ensure$;
