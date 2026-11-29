-- copilot:query SetStage :exec
-- copilot:no-workspace background worker progress on a claimed source
UPDATE knowledge.sources SET stage = @stage, chunks = @chunks, entities = @entities, relations = @relations, updated_at = @now WHERE id = @id;
