-- copilot:query SetStage :exec
-- copilot:no-workspace background worker progress on a claimed source; refreshes locked_at so a long run is not claimed again
UPDATE knowledge.sources SET stage = @stage, chunks = @chunks, entities = @entities, relations = @relations, locked_at = @now, updated_at = @now WHERE id = @id;
