-- Global MCP servers (plan 13 D17) live in the hidden workspace of kind 'integrations'; a workspace (in practice a project) links the
-- ones it uses. McpToolSource loads the servers of the workspace plus the linked ones.
CREATE TABLE tools.workspace_mcp_links (
    workspace_id  uuid        NOT NULL REFERENCES iam.workspaces (id),
    mcp_server_id uuid        NOT NULL REFERENCES tools.mcp_servers (id),
    created_by    uuid REFERENCES iam.users (id),
    created_at    timestamptz NOT NULL,
    PRIMARY KEY (workspace_id, mcp_server_id)
);
CREATE INDEX workspace_mcp_links_server ON tools.workspace_mcp_links (mcp_server_id);
