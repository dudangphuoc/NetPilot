-- Cost of a run in micro-USD (C-34): sum of its model calls priced by llm.models; 0 when no price is known.
ALTER TABLE runs.runs ADD COLUMN cost_micros bigint NOT NULL DEFAULT 0;
