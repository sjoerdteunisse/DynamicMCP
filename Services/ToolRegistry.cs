using System.Collections.Concurrent;
using ToolAPI.Models;

namespace ToolAPI.Services;

public class ToolRegistry : IToolRegistry
{
    private readonly ConcurrentDictionary<string, ToolDefinition> _tools = new(StringComparer.Ordinal);

    public bool TryAdd(ToolDefinition tool) => _tools.TryAdd(tool.Name, tool);

    public bool TryGet(string name, out ToolDefinition? tool) => _tools.TryGetValue(name, out tool);

    public bool TryRemove(string name) => _tools.TryRemove(name, out _);

    public IReadOnlyList<ToolDefinition> GetAll() => _tools.Values.ToList();

    public bool Contains(string name) => _tools.ContainsKey(name);
}
