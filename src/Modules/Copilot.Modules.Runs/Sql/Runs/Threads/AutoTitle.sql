-- copilot:query AutoTitle :exec
-- copilot:no-workspace the thread of a run that just finished; only replaces the first-message title, once
UPDATE runs.threads SET title = @title
WHERE id = @id AND title = @old AND deleted_at IS NULL
  AND (SELECT count(*) FROM runs.messages WHERE thread_id = @id AND role = 'assistant') = 1;
