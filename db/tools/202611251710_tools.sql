-- Tools (H04): MCP servers per workspace (HTTP, C-08). Their tools appear as <name>__<tool>; the optional
-- Authorization header value is sealed with SecretBox like provider keys.
CREATE SCHEMA tools;

CREATE TABLE tools.mcp_servers (
    id           uuid PRIMARY KEY,
    workspace_id uuid        NOT NULL REFERENCES iam.workspaces (id),
    name         text        NOT NULL,
    url          text        NOT NULL,
    auth_secret  bytea,
    key_version  int,
    auth_hint    text,
    created_by   uuid        REFERENCES iam.users (id),
    created_at   timestamptz NOT NULL,
    updated_at   timestamptz NOT NULL,
    deleted_at   timestamptz
);
CREATE UNIQUE INDEX mcp_servers_name ON tools.mcp_servers (workspace_id, name) WHERE deleted_at IS NULL;
