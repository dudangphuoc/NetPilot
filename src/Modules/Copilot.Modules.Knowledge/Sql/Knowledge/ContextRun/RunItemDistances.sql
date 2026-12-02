-- copilot:query RunItemDistances :many
-- copilot:no-workspace items are reached through a pack checked by ContextAccess
-- Smallest cosine distance between the question and any chunk of each item (C-56 D16); items without chunks are absent.
SELECT item_id, min(embedding <=> @query::halfvec)::float8 AS distance
FROM knowledge.context_chunks
WHERE item_id = ANY(@ids::uuid[])
GROUP BY item_id;
