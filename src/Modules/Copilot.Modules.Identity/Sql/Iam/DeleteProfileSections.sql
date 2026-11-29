-- copilot:query DeleteProfileSections :exec
DELETE FROM iam.workspace_profile_sections WHERE workspace_id = @workspace_id;
