-- copilot:query ListProfileSections :many
SELECT ordinal, title, body FROM iam.workspace_profile_sections WHERE workspace_id = @workspace_id ORDER BY ordinal;
