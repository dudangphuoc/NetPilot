-- copilot:query ThreadActivity :many
-- What the runs of a thread did besides the answer (reasoning, tool calls, approvals), kept in the Chatbox history.
SELECT e.run_id, e.type, e.payload::text AS payload
FROM runs.thread_runs tr
JOIN runs.events e ON e.run_id = tr.run_id
WHERE tr.thread_id = @thread_id
  AND e.type IN ('ReasoningDelta', 'ToolCallStarted', 'ToolCallArguments', 'ToolCallCompleted', 'ApprovalRequested', 'ApprovalResolved')
ORDER BY e.run_id, e.seq;
