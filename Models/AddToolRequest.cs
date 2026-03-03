using ModelContextProtocol.Protocol.Types;
using System.ComponentModel.DataAnnotations;

namespace ToolAPI.Models;

public class AddToolRequest
{
    [Required]
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    /// <summary>JSON string representing the JSON Schema for tool inputs.</summary>
    public string InputSchemaJson { get; set; } = "{\"type\":\"object\",\"properties\":{}}";

    public ToolAnnotations? Annotations { get; set; }

    [Required]
    public string EndpointUrl { get; set; } = string.Empty;
}
