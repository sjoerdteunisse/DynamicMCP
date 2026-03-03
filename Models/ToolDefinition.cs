using ModelContextProtocol.Protocol.Types;
using System.Text.Json;

namespace ToolAPI.Models;

public class ToolDefinition
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public JsonElement InputSchema { get; set; }
    public ToolAnnotations? Annotations { get; set; }
    public string EndpointUrl { get; set; } = string.Empty;
}
