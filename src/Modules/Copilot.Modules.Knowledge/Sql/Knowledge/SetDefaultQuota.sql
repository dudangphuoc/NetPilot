-- copilot:query SetDefaultQuota :exec
-- copilot:no-workspace the instance default quota
UPDATE knowledge.quota_default SET max_chunks = @max_chunks, max_pack_bytes = @max_pack_bytes WHERE id = 1;
