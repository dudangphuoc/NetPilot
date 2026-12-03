-- Task projects (C-63, D3): a project owns one hidden workspace (kind = 'project'); only 'standard' workspaces are listed.
ALTER TABLE iam.workspaces ADD COLUMN kind text NOT NULL DEFAULT 'standard' CHECK (kind IN ('standard', 'project'));
