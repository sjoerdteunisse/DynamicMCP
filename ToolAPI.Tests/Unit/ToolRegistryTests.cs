using System.Text.Json;
using ToolAPI.Models;
using ToolAPI.Services;

namespace ToolAPI.Tests.Unit;

public class ToolRegistryTests
{
    private static ToolDefinition MakeTool(string name) => new()
    {
        Name = name,
        EndpointUrl = "https://example.com",
        InputSchema = JsonDocument.Parse("{\"type\":\"object\",\"properties\":{}}").RootElement
    };

    [Fact]
    public void TryAdd_NewTool_ReturnsTrue()
    {
        var registry = new ToolRegistry();
        var result = registry.TryAdd(MakeTool("weather"));
        Assert.True(result);
    }

    [Fact]
    public void TryAdd_DuplicateTool_ReturnsFalse()
    {
        var registry = new ToolRegistry();
        registry.TryAdd(MakeTool("weather"));
        Assert.False(registry.TryAdd(MakeTool("weather")));
    }

    [Fact]
    public void TryGet_ExistingTool_ReturnsTrueAndTool()
    {
        var registry = new ToolRegistry();
        registry.TryAdd(MakeTool("weather"));

        var found = registry.TryGet("weather", out var tool);

        Assert.True(found);
        Assert.NotNull(tool);
        Assert.Equal("weather", tool.Name);
    }

    [Fact]
    public void TryGet_MissingTool_ReturnsFalse()
    {
        var registry = new ToolRegistry();
        Assert.False(registry.TryGet("missing", out _));
    }

    [Fact]
    public void TryRemove_ExistingTool_ReturnsTrueAndToolGone()
    {
        var registry = new ToolRegistry();
        registry.TryAdd(MakeTool("weather"));

        Assert.True(registry.TryRemove("weather"));
        Assert.False(registry.Contains("weather"));
    }

    [Fact]
    public void TryRemove_MissingTool_ReturnsFalse()
    {
        var registry = new ToolRegistry();
        Assert.False(registry.TryRemove("nonexistent"));
    }

    [Fact]
    public void GetAll_ReturnsAllAddedTools()
    {
        var registry = new ToolRegistry();
        registry.TryAdd(MakeTool("weather"));
        registry.TryAdd(MakeTool("stocks"));

        var all = registry.GetAll();
        Assert.Equal(2, all.Count);
        Assert.Contains(all, t => t.Name == "weather");
        Assert.Contains(all, t => t.Name == "stocks");
    }

    [Fact]
    public void Contains_ExistingTool_ReturnsTrue()
    {
        var registry = new ToolRegistry();
        registry.TryAdd(MakeTool("weather"));
        Assert.True(registry.Contains("weather"));
    }

    [Fact]
    public void Contains_MissingTool_ReturnsFalse()
    {
        var registry = new ToolRegistry();
        Assert.False(registry.Contains("weather"));
    }

    [Fact]
    public void ToolRegistry_IsCaseSensitive()
    {
        var registry = new ToolRegistry();
        registry.TryAdd(MakeTool("weather"));

        Assert.True(registry.Contains("weather"));
        Assert.False(registry.Contains("Weather"));
        Assert.False(registry.Contains("WEATHER"));
    }
}
