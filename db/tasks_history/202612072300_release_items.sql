-- W10d (D31): the task detail lists the releases (draft and published) whose collected item_refs hold the task;
-- ListReleasesForItem matches item_refs @> [{"item_id": …}], which this jsonb_path_ops index serves.
CREATE INDEX releases_item_refs ON tasks_history.releases USING gin (item_refs jsonb_path_ops);
