using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using ToolAPI.Models;
using ToolAPI.Services;

namespace ToolAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ToolController : ControllerBase
{
    private readonly IToolRegistry _toolRegistry;
    private readonly ILogger<ToolController> _logger;

    public ToolController(IToolRegistry toolRegistry, ILogger<ToolController> logger)
    {
        _toolRegistry = toolRegistry;
        _logger = logger;
    }

    /// <summary>Returns all registered tools.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ToolDefinition>), StatusCodes.Status200OK)]
    public IActionResult GetTools() => Ok(_toolRegistry.GetAll());

    /// <summary>Registers a new tool that MCP clients can invoke.</summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public IActionResult AddTool([FromBody] AddToolRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return BadRequest("Tool name is required.");

        if (string.IsNullOrWhiteSpace(request.EndpointUrl))
            return BadRequest("Endpoint URL is required.");

        if (!Uri.TryCreate(request.EndpointUrl.Split('{')[0], UriKind.Absolute, out _))
            return BadRequest("Endpoint URL is not a valid absolute URI.");

        if (_toolRegistry.Contains(request.Name))
            return Conflict($"Tool '{request.Name}' already exists.");

        JsonElement inputSchema;
        try
        {
            inputSchema = JsonSerializer.Deserialize<JsonElement>(request.InputSchemaJson);
        }
        catch (JsonException ex)
        {
            return BadRequest($"Invalid InputSchemaJson: {ex.Message}");
        }

        var tool = new ToolDefinition
        {
            Name = request.Name,
            Description = request.Description,
            InputSchema = inputSchema,
            Annotations = request.Annotations,
            EndpointUrl = request.EndpointUrl
        };

        _toolRegistry.TryAdd(tool);
        _logger.LogInformation("Tool '{ToolName}' registered at {EndpointUrl}", tool.Name, tool.EndpointUrl);
        return Ok(new { message = $"Tool '{tool.Name}' registered successfully." });
    }

    /// <summary>Removes a registered tool by name.</summary>
    [HttpDelete("{name}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult DeleteTool(string name)
    {
        if (!_toolRegistry.TryRemove(name))
            return NotFound($"Tool '{name}' not found.");

        _logger.LogInformation("Tool '{ToolName}' removed.", name);
        return Ok(new { message = $"Tool '{name}' removed successfully." });
    }
}
