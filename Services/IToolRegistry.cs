using ToolAPI.Models;

namespace ToolAPI.Services;

public interface IToolRegistry
{
    bool TryAdd(ToolDefinition tool);
    bool TryGet(string name, out ToolDefinition? tool);
    bool TryRemove(string name);
    IReadOnlyList<ToolDefinition> GetAll();
    bool Contains(string name);
}
