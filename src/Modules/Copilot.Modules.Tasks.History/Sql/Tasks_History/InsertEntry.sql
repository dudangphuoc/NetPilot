-- copilot:query InsertEntry :exec
INSERT INTO tasks_history.entries (id, workspace_id, project_id, item_id, kind, ref, body, author_person_id, author_user_id, at, editable, revision, updated_at)
VALUES (@id, @workspace_id, @project_id, @item_id, @kind, @ref_json::jsonb, @body, @author_person_id, @author_user_id, @at, @editable, 1, @at);
