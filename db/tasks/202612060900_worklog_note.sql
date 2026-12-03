-- Task worklogs (C-57, W8d): free-text note per entry, written from the task page. Existing rows get ''.
ALTER TABLE tasks.item_worklogs ADD COLUMN note text NOT NULL DEFAULT '' CHECK (length(note) <= 10000);
