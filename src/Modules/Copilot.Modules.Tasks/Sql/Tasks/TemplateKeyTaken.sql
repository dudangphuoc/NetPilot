-- copilot:query TemplateKeyTaken :scalar
-- copilot:no-workspace project keys are unique across live projects (a deleted project has no members left).
SELECT EXISTS (
    SELECT 1
    FROM tasks.projects p
    JOIN tasks.project_members m ON m.project_id = p.id
    WHERE p.key = @key
);
