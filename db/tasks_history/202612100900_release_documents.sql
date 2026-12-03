-- Plan 11 W9 (D25, U3): three documents per release (changes, user guide, cheat sheet), drafted by Copilot and edited by
-- people. Frozen together with their release: once the release is published no document row may change.
CREATE TABLE tasks_history.release_documents (
    id           uuid PRIMARY KEY,
    workspace_id uuid        NOT NULL REFERENCES iam.workspaces (id),
    release_id   uuid        NOT NULL,
    kind         text        NOT NULL CHECK (kind IN ('changes', 'user_guide', 'cheat_sheet')),
    body         text        NOT NULL CHECK (length(body) <= 200000),
    draft_source jsonb       NOT NULL DEFAULT '{}',
    updated_by   uuid REFERENCES iam.users (id),
    updated_at   timestamptz NOT NULL,
    UNIQUE (release_id, kind),
    FOREIGN KEY (workspace_id, release_id) REFERENCES tasks_history.releases (workspace_id, id)
);
CREATE INDEX release_documents_release ON tasks_history.release_documents (workspace_id, release_id);

CREATE FUNCTION tasks_history.release_documents_frozen() RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    IF EXISTS (SELECT 1 FROM tasks_history.releases r
               WHERE r.status = 'published'
                 AND r.id IN (CASE WHEN TG_OP = 'INSERT' THEN NEW.release_id ELSE OLD.release_id END,
                              CASE WHEN TG_OP = 'DELETE' THEN OLD.release_id ELSE NEW.release_id END)) THEN
        RAISE EXCEPTION 'documents of a published release are immutable' USING ERRCODE = 'check_violation';
    END IF;
    RETURN CASE WHEN TG_OP = 'DELETE' THEN OLD ELSE NEW END;
END $$;
CREATE TRIGGER release_documents_frozen BEFORE INSERT OR UPDATE OR DELETE ON tasks_history.release_documents
    FOR EACH ROW EXECUTE FUNCTION tasks_history.release_documents_frozen();
