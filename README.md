# DynamicMCP

Register any external HTTP API as an [MCP (Model Context Protocol)](https://modelcontextprotocol.io) tool at runtime — no restarts, no recompilation.

MCP clients such as Claude Desktop discover and invoke the registered tools transparently.

---

## Table of Contents

- [How it works](#how-it-works)
- [Quick start](#quick-start)
- [API reference](#api-reference)
- [Tool invocation logic](#tool-invocation-logic)
- [MCP client configuration](#mcp-client-configuration)
- [Running tests](#running-tests)
- [Project structure](#project-structure)

---

## How it works

```
MCP Client (Claude Desktop, etc.)
        │
        │  list_tools / call_tool
        ▼
  DynamicMCP Server  ──► Tool Registry (in-memory)
        │                        ▲
        │  HTTP call              │ POST /api/tool
        ▼                        │
  External API           REST Management API
```

1. **Register** a tool via `POST /api/tool`, providing the external API URL and its JSON Schema.
2. **Discover** – any MCP client connected to DynamicMCP can now `list_tools` and see the new tool.
3. **Invoke** – when the client calls the tool, DynamicMCP builds the correct HTTP request (GET with URL substitution or POST with JSON body) and returns the response.

---

## Quick start

**Prerequisites:** [.NET 9 SDK](https://dotnet.microsoft.com/download)

```bash
git clone https://github.com/sjoerdteunisse/DynamicMCP.git
cd DynamicMCP
dotnet run
```

Swagger UI is available at `http://localhost:5059` in development.

---

## API reference

### `GET /api/tool`

Returns all currently registered tools.

**Response** `200 OK`

```json
[
  {
    "name": "weather_berlin",
    "description": "Current weather for Berlin",
    "endpointUrl": "https://api.open-meteo.com/v1/forecast?latitude=52.52&longitude=13.41"
  }
]
```

---

### `POST /api/tool`

Registers a new tool.

**Request body**

| Field            | Type   | Required | Description |
|------------------|--------|----------|-------------|
| `name`           | string | ✓        | Unique tool identifier (used by MCP clients) |
| `description`    | string |          | Human-readable description shown to clients |
| `inputSchemaJson`| string |          | JSON Schema (as string) describing the tool's input parameters |
| `annotations`    | object |          | MCP `ToolAnnotations` hints (`readOnlyHint`, `destructiveHint`, …) |
| `endpointUrl`    | string | ✓        | Target API URL; may contain `{paramName}` placeholders |

**Response** `200 OK` on success, `400 Bad Request` on validation error, `409 Conflict` if name already exists.

#### Example – dynamic input (URL placeholder)

```json
{
  "name": "weather_by_latitude",
  "description": "Fetches weather for a given latitude (Berlin longitude fixed)",
  "inputSchemaJson": "{\"type\":\"object\",\"properties\":{\"latitude\":{\"type\":\"number\"}},\"required\":[\"latitude\"]}",
  "annotations": {
    "title": "Weather by latitude",
    "readOnlyHint": true,
    "destructiveHint": false,
    "idempotentHint": true,
    "openWorldHint": false
  },
  "endpointUrl": "https://api.open-meteo.com/v1/forecast?latitude={latitude}&longitude=13.41&current=temperature_2m,wind_speed_10m&hourly=temperature_2m,relative_humidity_2m,wind_speed_10m"
}
```

#### Example – no input (fixed GET)

```json
{
  "name": "weather_berlin",
  "description": "Current and hourly weather forecast for Berlin",
  "inputSchemaJson": "{\"type\":\"object\",\"properties\":{},\"required\":[]}",
  "annotations": {
    "title": "Berlin Weather",
    "readOnlyHint": true,
    "destructiveHint": false,
    "idempotentHint": true,
    "openWorldHint": false
  },
  "endpointUrl": "https://api.open-meteo.com/v1/forecast?latitude=52.52&longitude=13.41&current=temperature_2m,wind_speed_10m&hourly=temperature_2m,relative_humidity_2m,wind_speed_10m"
}
```

#### Example – POST body (no placeholders, non-empty schema)

```json
{
  "name": "echo",
  "description": "Echoes the posted JSON back",
  "inputSchemaJson": "{\"type\":\"object\",\"properties\":{\"message\":{\"type\":\"string\"}}}",
  "endpointUrl": "https://httpbin.org/post"
}
```

---

### `DELETE /api/tool/{name}`

Removes a registered tool.

**Response** `200 OK` on success, `404 Not Found` if the tool does not exist.

---

### `GET /health`

ASP.NET Core health-check endpoint. Returns `200 Healthy` when the server is running.

---

## Tool invocation logic

When an MCP client calls a tool, DynamicMCP chooses the HTTP strategy based on the registered schema and URL:

| Condition | HTTP method |
|-----------|-------------|
| URL contains `{placeholder}` | **GET** — placeholders replaced with input values; remaining inputs appended as query parameters |
| Empty `properties` in input schema | **GET** — URL called as-is |
| Non-empty schema, no placeholders | **POST** — inputs sent as JSON body |

All HTTP requests use a shared `HttpClient` with a **30-second timeout**.

---

## MCP client configuration

Add DynamicMCP as an MCP server in your client's configuration. Example for **Claude Desktop** (`claude_desktop_config.json`):

```json
{
  "mcpServers": {
    "dynamicmcp": {
      "url": "http://localhost:5059/mcp"
    }
  }
}
```

The server uses the [Streamable HTTP transport](https://modelcontextprotocol.io/specification/2025-03-26/basic/transports#streamable-http) introduced in MCP 2025-03-26.

---

## Running tests

```bash
dotnet test
```

The test suite contains:

- **Unit tests** (`ToolAPI.Tests/Unit/`) — cover URL placeholder substitution, query-string building, schema detection, and registry CRUD operations.
- **Integration tests** (`ToolAPI.Tests/Integration/`) — spin up the full ASP.NET Core pipeline in-process (`WebApplicationFactory`) and exercise every REST endpoint, including error cases and the health check.

---

## Project structure

```
DynamicMCP/
├── Controllers/
│   └── ToolController.cs      # REST endpoints: GET, POST, DELETE /api/tool
├── Models/
│   ├── ToolDefinition.cs      # Core tool entity
│   └── AddToolRequest.cs      # Request model for POST /api/tool
├── Services/
│   ├── IToolRegistry.cs       # Registry abstraction
│   ├── ToolRegistry.cs        # Thread-safe in-memory implementation
│   └── CallToolHandler.cs     # Handles MCP call_tool requests
├── ToolAPI.Tests/
│   ├── Unit/
│   │   ├── CallToolHandlerTests.cs
│   │   └── ToolRegistryTests.cs
│   └── Integration/
│       └── ToolControllerTests.cs
├── Program.cs                 # Application entry point and DI setup
└── ToolAPI.csproj
```

---

## License

MIT © 2025 AXR
