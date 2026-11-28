-- copilot:query GetLandingProfileId :scalar
-- copilot:no-workspace public landing page: finds the main workspace, whose profile is shown only when marked so
SELECT p.workspace_id FROM iam.workspace_profiles p JOIN iam.workspaces w ON w.id = p.workspace_id
WHERE w.slug = 'main' AND w.deleted_at IS NULL AND p.show_on_landing;
