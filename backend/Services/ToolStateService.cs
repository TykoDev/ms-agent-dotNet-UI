using System.Collections.Concurrent;

namespace Backend.Services;

public interface IToolStateService
{
    bool? GetEnabled(string toolId);
    void SetEnabled(string toolId, bool enabled);
}

public sealed class ToolStateService : IToolStateService
{
    private readonly ConcurrentDictionary<string, bool> _enabled = new(StringComparer.OrdinalIgnoreCase);

    public bool? GetEnabled(string toolId)
    {
        return _enabled.TryGetValue(toolId, out var value) ? value : null;
    }

    public void SetEnabled(string toolId, bool enabled)
    {
        _enabled[toolId] = enabled;
    }
}
