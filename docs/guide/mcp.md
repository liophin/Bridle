# MCP servers

`.mcp.json.example` configures two Model Context Protocol servers for agents. Both are read-only by design:
an agent can look at the database and at GitHub, never change them.

## Setup

1. Copy the example: `cp .mcp.json.example .mcp.json`. `.mcp.json` is ignored by git and protected from agent
   writes, because it can end up holding credentials.
2. Export the credentials in your shell (or your agent's environment), never in the file:

   ```bash
   export BRIDLE_MCP_DATABASE_URI="postgresql://bridle_readonly:<password>@localhost:5432/bridle"
   export GITHUB_PERSONAL_ACCESS_TOKEN="<fine-grained token, read-only>"
   ```

3. Restart the agent so it picks the servers up.

## PostgreSQL

The server ([`postgres-mcp`](https://github.com/crystaldba/postgres-mcp), run with `uvx`) uses
`--access-mode=restricted`, which allows only read-only statements. Do not rely on that alone: connect it as a role
that cannot write in the first place. On a development database:

```sql
CREATE ROLE bridle_readonly LOGIN PASSWORD '<choose one>';
GRANT CONNECT ON DATABASE bridle TO bridle_readonly;
GRANT USAGE ON SCHEMA public TO bridle_readonly;
GRANT SELECT ON ALL TABLES IN SCHEMA public TO bridle_readonly;
ALTER DEFAULT PRIVILEGES IN SCHEMA public GRANT SELECT ON TABLES TO bridle_readonly;
```

Point it at development or a sanitised copy, never at production data with personal information in it.

## GitHub

The official [GitHub MCP server](https://github.com/github/github-mcp-server) runs in Docker with
`GITHUB_READ_ONLY=1`, which removes every tool that writes. Give it a fine-grained personal access token scoped to
this repository with read-only permissions (contents, issues, pull requests, actions).

## Other agents

The file follows the common `mcpServers` shape. Tools that use a different file name or format need the same two
servers with the same flags; keep them read-only.
