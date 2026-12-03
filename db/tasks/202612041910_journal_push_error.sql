-- A Copilot comment or worklog that an external system refused for good (4xx such as body too long, time tracking off,
-- issue gone) keeps external_id NULL and records why in push_error; pending lists skip it so it never blocks the outbox.
ALTER TABLE tasks.item_comments ADD COLUMN push_error text CHECK (push_error IS NULL OR length(push_error) <= 400);
ALTER TABLE tasks.item_worklogs ADD COLUMN push_error text CHECK (push_error IS NULL OR length(push_error) <= 400);
