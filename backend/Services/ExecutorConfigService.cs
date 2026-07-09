using System.Collections.Concurrent;
using Backend.Models;

namespace Backend.Services;

public interface IExecutorConfigService
{
    ExecutorConfig GetConfigForTool(string toolName);
    IReadOnlyList<ExecutorConfig> GetAll();
    void Upsert(ExecutorConfig config);
    IReadOnlyDictionary<string, IReadOnlyList<string>> GetProviderOptions();
}

public sealed record ExecutorConfig
{
    public required string Tool { get; init; } // e.g., "search", "knowledge-base"
    public string Mode { get; init; } = "single"; // single | parallel
    public IReadOnlyList<string> SelectedProviders { get; init; } = Array.Empty<string>(); // e.g., ["bing"], ["brave"], or both
}

public sealed class ExecutorConfigService : IExecutorConfigService
{
    private readonly ConcurrentDictionary<string, ExecutorConfig> _configs = new(StringComparer.OrdinalIgnoreCase);

    public ExecutorConfigService(IConfiguration configuration)
    {
        // Seed defaults for known tools using configuration presence
        var braveConfigured = !string.IsNullOrWhiteSpace(configuration["Search:Brave:Endpoint"]) && !string.IsNullOrWhiteSpace(configuration["Search:Brave:ApiKey"]);
        var bingConfigured = !string.IsNullOrWhiteSpace(configuration["Search:Bing:Endpoint"]) && !string.IsNullOrWhiteSpace(configuration["Search:Bing:ApiKey"]);

        if (braveConfigured)
        {
            _configs["search"] = new ExecutorConfig { Tool = "search", Mode = "single", SelectedProviders = new[] { "brave" } };
        }
        else if (bingConfigured)
        {
            _configs["search"] = new ExecutorConfig { Tool = "search", Mode = "single", SelectedProviders = new[] { "bing" } };
        }
        else
        {
            _configs["search"] = new ExecutorConfig { Tool = "search", Mode = "single", SelectedProviders = Array.Empty<string>() };
        }

        var kbConfigured = !string.IsNullOrWhiteSpace(configuration["KnowledgeBase:AzureAISearch:Endpoint"]) && !string.IsNullOrWhiteSpace(configuration["KnowledgeBase:AzureAISearch:ApiKey"]) && !string.IsNullOrWhiteSpace(configuration["KnowledgeBase:AzureAISearch:Index"]);
        _configs["knowledge-base"] = new ExecutorConfig { Tool = "knowledge-base", Mode = "single", SelectedProviders = kbConfigured ? new[] { "azure-search" } : Array.Empty<string>() };
    }

    public ExecutorConfig GetConfigForTool(string toolName)
    {
        if (_configs.TryGetValue(toolName, out var cfg))
        {
            return cfg;
        }
        // Default empty config
        var def = new ExecutorConfig { Tool = toolName, Mode = "single", SelectedProviders = Array.Empty<string>() };
        _configs[toolName] = def;
        return def;
    }

    public IReadOnlyList<ExecutorConfig> GetAll() => _configs.Values.OrderBy(c => c.Tool, StringComparer.OrdinalIgnoreCase).ToArray();

    public void Upsert(ExecutorConfig config)
    {
        _configs[config.Tool] = config with
        {
            Tool = config.Tool.Trim(),
            Mode = string.IsNullOrWhiteSpace(config.Mode) ? "single" : config.Mode.Trim(),
            SelectedProviders = (config.SelectedProviders ?? Array.Empty<string>()).Select(p => p.Trim()).Where(p => p.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToArray()
        };
    }

    public IReadOnlyDictionary<string, IReadOnlyList<string>> GetProviderOptions()
    {
        // Declare known provider options by tool name; can be extended
        var map = new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase);
        map["search"] = new[] { "bing", "brave" };
        map["knowledge-base"] = new[] { "azure-search" };
        return map;
    }
}
