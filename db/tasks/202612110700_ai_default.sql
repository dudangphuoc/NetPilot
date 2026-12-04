-- Global default AI provider of Tasks: one row (id = 1), set in Global settings by integrations admins.
-- A project without its own bot_connection_id inherits it (project chat, report summaries, BOT runs).
CREATE TABLE tasks.ai_default (
    id            smallint PRIMARY KEY CHECK (id = 1),
    connection_id uuid,
    model         text CHECK (model IS NULL OR length(model) BETWEEN 1 AND 200),
    updated_by    uuid REFERENCES iam.users (id),
    updated_at    timestamptz NOT NULL
);
