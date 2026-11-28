-- copilot:query GetWorkspaceProfile :one
SELECT workspace_id, assistant_name, creator_name, creator_title, about, website_url, repo_url, contact_email, show_on_landing, updated_at
FROM iam.workspace_profiles WHERE workspace_id = @workspace_id;
