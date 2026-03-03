# CLAUDE.md — DynamicMCP Server

This file provides guidance for AI assistants (Claude and others) working in this repository.

## Project Overview

**DynamicMCP** is a lightweight ASP.NET Core server that implements the [Model Context Protocol (MCP)](https://modelcontextprotocol.io). It allows MCP clients (such as Claude Desktop) to dynamically register and call HTTP-backed tools at runtime — without restarting the server.

- **Language/Framework**: C# 13, .NET 9, ASP.NET Core
- **MCP Package**: `ModelContextProtocol` + `ModelContextProtocol.AspNetCore` v0.1.0-preview.11
- **API Docs**: Swagger UI available at the root URL in Development mode

---

## Repository Structure

```
DynamicMCP/
├── Controllers/
│   └── ToolController.cs       # REST endpoint for registering tools
├── Services/
│   └── CallToolHandler.cs      # MCP tool execution logic (HTTP forwarding)
├── Properties/
│   └── launchSettings.json     # Launch profiles (HTTP :5059, HTTPS :7054)
├── Program.cs                  # App entry point, DI setup, MCP server config
├── ToolAPI.csproj              # Project file (.NET 9, NuGet deps)
├── ToolAPI.sln                 # Visual Studio solution
├── appsettings.json            # Logging config, AllowedHosts
├── appsettings.Development.json
├── README.md
└── CLAUDE.md                   # This file
```

---

## Key Architecture Concepts

### Runtime Tool Registry
Tools are stored in a singleton `ConcurrentDictionary<string, ToolDefinition>` (keyed by tool name). There is no persistence — the registry is lost on restart. Tools are registered via the REST API and served to MCP clients.

### Data Flow
```
MCP Client
    │
    ├─ tools/list ──► ListToolsHandler (Program.cs) ──► reads ConcurrentDictionary
    │
    └─ tools/call ──► CallToolHandler.Handler() ──► HTTP GET or POST ──► external API
         ▲
         │
POST /api/tool ──► ToolController.AddTool() ──► writes ConcurrentDictionary
```

### HTTP Routing Logic in `CallToolHandler`
When a tool is called, the handler picks the HTTP method as follows:

| Condition | Behaviour |
|---|---|
| `EndpointUrl` contains `{paramName}` | GET with URL placeholder substitution |
| `InputSchema.properties` is empty | GET to `EndpointUrl` as-is |
| Otherwise | POST with JSON body |

Remaining schema properties that did not match placeholders are appended as query parameters.

---

## Development Workflow

### Build & Run

```bash
# Restore & build
dotnet build ToolAPI.sln

# Run (Development mode — Swagger UI at http://localhost:5059/)
dotnet run --project ToolAPI.csproj
```

There are no custom build scripts. Standard `dotnet` CLI is sufficient.

### No Test Project
The repository currently has no automated test project. When adding tests, create a separate `ToolAPI.Tests` project and reference the main project.

### Adding a Tool at Runtime

```bash
# Register a no-input GET tool
curl -X POST http://localhost:5059/api/tool \
  -H "Content-Type: application/json" \
  -d '{
    "name": "my_tool",
    "description": "Calls my external service",
    "inputSchemaJson": "{\"type\":\"object\",\"properties\":{},\"required\":[]}",
    "endpointUrl": "https://example.com/api/data"
  }'

# Register a parameterised GET tool (URL placeholder)
curl -X POST http://localhost:5059/api/tool \
  -H "Content-Type: application/json" \
  -d '{
    "name": "my_param_tool",
    "description": "Calls my service with a param",
    "inputSchemaJson": "{\"type\":\"object\",\"properties\":{\"city\":{\"type\":\"string\"}},\"required\":[\"city\"]}",
    "endpointUrl": "https://example.com/api/data/{city}"
  }'
```

---

## Coding Conventions

### Naming
- **Classes / Properties**: PascalCase (`ToolDefinition`, `EndpointUrl`)
- **Private fields**: underscore prefix + camelCase (`_toolRegistry`)
- **Parameters / local vars**: camelCase

### C# Style
- Nullable reference types enabled (`<Nullable>enable</Nullable>`) — always handle potential nulls
- Implicit usings enabled — no need to add `using System;` etc. for BCL types
- Top-level statements in `Program.cs`
- `async/await` with `ValueTask` where appropriate (MCP handler signatures use `ValueTask`)

### Models
Models are currently co-located in `Controllers/ToolController.cs`. If the project grows, prefer moving them to a `Models/` directory.

### Error Handling
- Validate inputs at the controller boundary; return `BadRequest(...)` for invalid data
- Use `try/catch` only for expected failure modes (e.g., JSON parsing)
- Return MCP `CallToolResponse { IsError = true }` for tool execution failures rather than throwing

### Thread Safety
The `ConcurrentDictionary<string, ToolDefinition>` is registered as a singleton and is the single source of truth for all registered tools. Always use its thread-safe methods (`TryAdd`, `ContainsKey`, etc.).

---

## Key Files Reference

| File | Responsibility |
|---|---|
| `Program.cs` | DI wiring, MCP server setup, middleware pipeline |
| `Controllers/ToolController.cs` | `POST /api/tool` — validates & registers tools; also contains all data model classes |
| `Services/CallToolHandler.cs` | Receives MCP `tools/call` requests and forwards them to the registered endpoint |
| `ToolAPI.csproj` | NuGet package versions; target framework |

---

## Important Constraints & Gotchas

1. **No persistence** — the tool registry is in-memory only. Tools must be re-registered after a server restart.
2. **Duplicate tool names** — `AddTool` rejects duplicates with a `400 Bad Request`. There is no update/delete endpoint; restart the server to clear the registry.
3. **`InputSchema` must be valid JSON** — the `inputSchemaJson` field is a JSON-serialised string, not an inline object. Malformed JSON causes a `400`.
4. **`InputSchema.properties` must exist** — `CallToolHandler` calls `.GetProperty("properties")` unconditionally; a schema without a `properties` key will throw. Always include `"properties": {}` even for no-input tools.
5. **SSRF risk** — `EndpointUrl` is used directly in `HttpClient` calls with no allow-list. Do not expose this API to untrusted callers in production.
6. **MCP package is pre-release** — `0.1.0-preview.11` may have breaking changes. Check the package changelog before upgrading.

---

## MCP Client Configuration (Claude Desktop Example)

Add to your Claude Desktop `claude_desktop_config.json`:

```json
{
  "mcpServers": {
    "dynamicmcp": {
      "url": "http://localhost:5059/sse"
    }
  }
}
```

The MCP endpoint is served via HTTP transport at `/sse` (Server-Sent Events) by `app.MapMcp()`.
