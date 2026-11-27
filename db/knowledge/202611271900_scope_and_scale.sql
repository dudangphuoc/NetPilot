-- Knowledge scope (C-41): owner_user_id NULL = shared with the whole workspace; set = private to that user (all their
-- chats in the workspace). Chat attachments stay scoped by thread_id. Indexes for filtered search and paged lists;
-- chunks of deleted sources go (search no longer filters them); HNSW iterative scans keep filtered k-NN complete.
ALTER TABLE knowledge.sources ADD COLUMN owner_user_id uuid REFERENCES iam.users (id);
ALTER TABLE knowledge.chunks ADD COLUMN owner_user_id uuid;
DROP INDEX knowledge.sources_workspace;
CREATE INDEX sources_scope ON knowledge.sources (workspace_id, owner_user_id, created_at DESC, id) WHERE deleted_at IS NULL;
CREATE INDEX sources_thread ON knowledge.sources (workspace_id, thread_id) WHERE deleted_at IS NULL AND thread_id IS NOT NULL;
CREATE INDEX chunks_scope ON knowledge.chunks (workspace_id, owner_user_id, thread_id);
DELETE FROM knowledge.chunks c USING knowledge.sources s WHERE s.id = c.source_id AND s.deleted_at IS NOT NULL;
DO $$ BEGIN
  EXECUTE format('ALTER DATABASE %I SET hnsw.iterative_scan = %L', current_database(), 'relaxed_order');
  EXECUTE format('ALTER DATABASE %I SET hnsw.ef_search = 100', current_database());
END $$;
