-- Tool-calling measurement (C-50): cases belong to a suite (default | tools | custom) and may carry an earlier
-- conversation (history: alternating user / assistant texts); a run records the model, suite and repeat count and
-- writes its results as it goes.
ALTER TABLE evals.cases ADD COLUMN suite text NOT NULL DEFAULT 'default' CHECK (length(suite) BETWEEN 1 AND 40);
ALTER TABLE evals.cases ADD COLUMN history jsonb NOT NULL DEFAULT '[]';
ALTER TABLE evals.runs ADD COLUMN model text NOT NULL DEFAULT '' CHECK (length(model) <= 120);
ALTER TABLE evals.runs ADD COLUMN suite text NOT NULL DEFAULT '';
ALTER TABLE evals.runs ADD COLUMN repeats integer NOT NULL DEFAULT 1 CHECK (repeats BETWEEN 1 AND 5);
