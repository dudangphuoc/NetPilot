-- Instance-wide knowledge (C-48): sources an instance admin marks instance_wide are searched from every workspace
-- (e.g. documents about the maker of this Copilot). They live in the workspace they were uploaded from; chunks copy
-- the flag so search filters on chunks alone.
ALTER TABLE knowledge.sources ADD COLUMN instance_wide boolean NOT NULL DEFAULT false;
ALTER TABLE knowledge.chunks ADD COLUMN instance_wide boolean NOT NULL DEFAULT false;
CREATE INDEX chunks_instance ON knowledge.chunks (instance_wide) WHERE instance_wide;
