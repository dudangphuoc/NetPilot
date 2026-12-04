-- Attachments imported from an integration (Jira) remember where they came from. A unique (source, external_id) per task makes
-- re-syncs idempotent; a soft-deleted imported attachment keeps its row so the next sync does not bring it back.
ALTER TABLE tasks.item_attachments ADD COLUMN source text, ADD COLUMN external_id text;
CREATE UNIQUE INDEX item_attachments_external ON tasks.item_attachments (workspace_id, item_id, source, external_id) WHERE external_id IS NOT NULL;
