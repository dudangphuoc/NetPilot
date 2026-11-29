-- copilot:query CreateSchema :exec
CREATE SCHEMA IF NOT EXISTS mem;
CREATE TABLE IF NOT EXISTS mem.chunks (id uuid PRIMARY KEY, workspace_id uuid NOT NULL, source_id text NOT NULL, text text NOT NULL, embedding vector(3) NOT NULL);
CREATE INDEX IF NOT EXISTS chunks_embedding_hnsw ON mem.chunks USING hnsw (embedding vector_cosine_ops);
TRUNCATE mem.chunks;
