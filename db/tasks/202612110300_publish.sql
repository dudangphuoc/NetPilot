-- Public read-only projects (plan 13 D24): a random 16-char base32 slug while published; turning it off clears both columns so old links die.
ALTER TABLE tasks.projects
    ADD COLUMN published_at timestamptz,
    ADD COLUMN public_slug text UNIQUE CHECK (public_slug IS NULL OR public_slug ~ '^[A-Z2-7]{16}$'),
    ADD COLUMN public_show_comments boolean NOT NULL DEFAULT false,
    ADD CONSTRAINT projects_public_slug CHECK ((published_at IS NULL) = (public_slug IS NULL));
ALTER TABLE tasks.project_fields ADD COLUMN public_hidden boolean NOT NULL DEFAULT false;
