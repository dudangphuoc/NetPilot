-- copilot:query UpsertWorkspaceProfile :exec
INSERT INTO iam.workspace_profiles (workspace_id, assistant_name, creator_name, creator_title, about, website_url, repo_url, contact_email,
                                    show_on_landing, updated_by, updated_at)
VALUES (@workspace_id, @assistant_name, @creator_name, @creator_title, @about, @website_url, @repo_url, @contact_email, @show_on_landing, @updated_by, @now)
ON CONFLICT (workspace_id) DO UPDATE SET
    assistant_name = excluded.assistant_name, creator_name = excluded.creator_name, creator_title = excluded.creator_title,
    about = excluded.about, website_url = excluded.website_url, repo_url = excluded.repo_url, contact_email = excluded.contact_email,
    show_on_landing = excluded.show_on_landing, updated_by = excluded.updated_by, updated_at = excluded.updated_at;
