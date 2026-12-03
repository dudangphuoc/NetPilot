-- copilot:query BotRunAnswers :many
-- Run status and latest answer for the prompts of the BOT thread; the answer is the assistant child of the prompt.
SELECT q.id AS message_id, r.status AS run_status,
       (SELECT a.text FROM runs.messages a WHERE a.thread_id = q.thread_id AND a.parent_id = q.id AND a.role = 'assistant'
        ORDER BY a.created_at DESC LIMIT 1) AS answer
FROM runs.messages q
JOIN runs.threads t ON t.id = q.thread_id AND t.workspace_id = @workspace_id
LEFT JOIN runs.thread_runs tr ON tr.user_message_id = q.id
LEFT JOIN runs.runs r ON r.id = tr.run_id AND r.workspace_id = @workspace_id
WHERE q.thread_id = @thread_id AND q.id = ANY(@message_ids);
