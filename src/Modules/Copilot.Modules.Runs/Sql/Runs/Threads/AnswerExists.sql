-- copilot:query AnswerExists :scalar
SELECT EXISTS (SELECT 1 FROM runs.messages WHERE run_id = @run_id AND role = 'assistant');
