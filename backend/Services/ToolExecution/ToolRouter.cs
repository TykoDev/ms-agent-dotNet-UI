using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace Backend.Services.ToolExecution;

public sealed class ToolRouter : IToolRouter
{
    private readonly ConcurrentDictionary<string, IToolExecutor> _executors;
    private readonly ILogger<ToolRouter> _logger;

    public ToolRouter(IEnumerable<IToolExecutor> executors, ILogger<ToolRouter> logger)
    {
        _logger = logger;
        _executors = new ConcurrentDictionary<string, IToolExecutor>(
            executors.ToDictionary(e => e.Name, e => e, StringComparer.OrdinalIgnoreCase),
            StringComparer.OrdinalIgnoreCase);

        // Map known alias tool ids to their primary executors.
        // 'search-bing' and 'search-brave' should route to the unified 'search' executor.
        if (_executors.TryGetValue("search", out var search))
        {
            _executors.TryAdd("search-brave", search);
            _executors.TryAdd("search-bing", search);
        }
    }

    public bool TryResolve(string name, out IToolExecutor executor)
    {
        if (_executors.TryGetValue(name, out executor!))
        {
            return true;
        }

        _logger.LogWarning("No executor registered for tool {ToolName}", name);
        executor = null!;
        return false;
    }
}
