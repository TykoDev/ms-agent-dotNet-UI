using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Backend.Models;

namespace Backend.Services;

public class ToolCatalogService : IToolCatalog
{
    private readonly ConcurrentDictionary<string, ToolDefinition> _tools = new(StringComparer.OrdinalIgnoreCase);
    private readonly ILogger<ToolCatalogService> _logger;
    private readonly string _contentRoot;
    private static readonly JsonSerializerOptions SampleSerializerOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    public ToolCatalogService(IHostEnvironment environment, ILogger<ToolCatalogService> logger)
    {
        _contentRoot = environment.ContentRootPath;
        _logger = logger;
        SeedBuiltInTools();
    }

    public Task<IReadOnlyList<ToolDefinition>> GetByCategoryAsync(string category, CancellationToken ct)
    {
        var items = _tools.Values
            .Where(tool => string.Equals(tool.Category, category, StringComparison.OrdinalIgnoreCase))
            .OrderBy(tool => tool.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        return Task.FromResult((IReadOnlyList<ToolDefinition>)items);
    }

    public Task<IReadOnlyList<ToolDefinition>> GetAllAsync(CancellationToken ct)
    {
        IReadOnlyList<ToolDefinition> snapshot = _tools.Values
            .OrderBy(tool => tool.Category, StringComparer.OrdinalIgnoreCase)
            .ThenBy(tool => tool.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        return Task.FromResult(snapshot);
    }

    public Task<ToolDefinition> AddCustomToolAsync(CustomToolRequest request, CancellationToken ct)
    {
        var definition = new ToolDefinition
        {
            Id = request.Id.Trim(),
            Name = request.Name.Trim(),
            Description = request.Description?.Trim() ?? string.Empty,
            Category = string.IsNullOrWhiteSpace(request.Category) ? "tools" : request.Category.Trim(),
            Metadata = request.Metadata is null
                ? new Dictionary<string, string>()
                : new Dictionary<string, string>(request.Metadata, StringComparer.OrdinalIgnoreCase)
        };

        _tools[definition.Id] = definition;
        _logger.LogInformation("Custom tool {ToolId} registered under category {Category}", definition.Id, definition.Category);
        return Task.FromResult(definition);
    }

    private void SeedBuiltInTools()
    {
        foreach (var tool in GetDefaultTools())
        {
            _tools.TryAdd(tool.Id, tool);
        }

        foreach (var function in GetSampleFunctions())
        {
            _tools.TryAdd(function.Id, function);
        }
    }

    private static IEnumerable<ToolDefinition> GetDefaultTools()
    {
        yield return new ToolDefinition
        {
            Id = "search-bing",
            Name = "Bing Web Search",
            Description = "Perform web searches using Bing Web Search API.",
            Category = "tools",
            Metadata = new Dictionary<string, string>
            {
                ["capability"] = "search",
                ["provider"] = "bing"
            }
        };

        yield return new ToolDefinition
        {
            Id = "search-brave",
            Name = "Brave Web Search",
            Description = "Perform web searches using Brave Search API.",
            Category = "tools",
            Metadata = new Dictionary<string, string>
            {
                ["capability"] = "search",
                ["provider"] = "brave"
            }
        };

        yield return new ToolDefinition
        {
            Id = "calculator",
            Name = "Calculator",
            Description = "Execute arithmetic expressions safely on behalf of the agent.",
            Category = "tools",
            Metadata = new Dictionary<string, string>
            {
                ["type"] = "function",
                ["language"] = "csharp"
            }
        };

        yield return new ToolDefinition
        {
            Id = "knowledge-base",
            Name = "Knowledge Base Lookup",
            Description = "Query curated documentation or FAQ content.",
            Category = "tools",
            Metadata = new Dictionary<string, string>
            {
                ["capability"] = "kb",
                ["provider"] = "azure-search"
            }
        };

        yield return new ToolDefinition
        {
            Id = "run_workflow",
            Name = "Run Workflow",
            Description = "Execute a predefined workflow by id (e.g., search -> fetch -> kb -> synthesize).",
            Category = "tools",
            Metadata = new Dictionary<string, string>
            {
                ["params"] = "workflowId, query"
            }
        };

        yield return new ToolDefinition
        {
            Id = "format_web_results",
            Name = "Format Web Results",
            Description = "Format search result JSON into Markdown with links, snippets, and HTML container.",
            Category = "tools",
            Metadata = new Dictionary<string, string>
            {
                ["capability"] = "formatting",
                ["accepts"] = "results[]|items[]|web[]",
                ["returns"] = "markdown"
            }
        };
    }

    private IEnumerable<ToolDefinition> GetSampleFunctions()
    {
        var samplesRoot = ResolveSamplesDirectory();
        if (samplesRoot is null)
        {
            _logger.LogWarning("Function samples directory not found; using fallback definitions.");
            return GetStaticFunctionFallback();
        }

        _logger.LogInformation("Loading function samples from {Directory}", samplesRoot);

        var functions = new List<ToolDefinition>();
        foreach (var file in Directory.EnumerateFiles(samplesRoot, "*.json", SearchOption.TopDirectoryOnly))
        {
            try
            {
                using var stream = File.OpenRead(file);
                var sample = JsonSerializer.Deserialize<FunctionSample>(stream, SampleSerializerOptions);
                if (sample is null || string.IsNullOrWhiteSpace(sample.Id) || string.IsNullOrWhiteSpace(sample.Name))
                {
                    continue;
                }

                var metadata = sample.Metadata is null
                    ? new Dictionary<string, string>()
                    : new Dictionary<string, string>(sample.Metadata, StringComparer.OrdinalIgnoreCase);

                functions.Add(new ToolDefinition
                {
                    Id = sample.Id.Trim(),
                    Name = sample.Name.Trim(),
                    Description = sample.Description?.Trim() ?? string.Empty,
                    Category = "tools",
                    Metadata = metadata
                });
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to load function sample from {Path}", file);
            }
        }

        return functions.Count > 0 ? functions : GetStaticFunctionFallback();
    }

    private static IEnumerable<ToolDefinition> GetStaticFunctionFallback()
    {
        yield return new ToolDefinition
        {
            Id = "agent_running",
            Name = "Agent Quickstart",
            Description = "Baseline agent run loop sample.",
            Category = "tools"
        };
        yield return new ToolDefinition
        {
            Id = "agent_multiturnconversation",
            Name = "Multi-turn Conversation",
            Description = "Adds conversation state management capabilities.",
            Category = "tools"
        };
        yield return new ToolDefinition
        {
            Id = "agent_usingfunctiontools",
            Name = "Function Tools Integration",
            Description = "Demonstrates calling function tools from the agent.",
            Category = "tools"
        };
    }

    private string? ResolveSamplesDirectory()
    {
        var primary = Path.Combine(_contentRoot, "samples", "functions");
        if (Directory.Exists(primary))
        {
            return primary;
        }

        var parent = Directory.GetParent(_contentRoot)?.FullName;
        if (!string.IsNullOrEmpty(parent))
        {
            var fallback = Path.Combine(parent, "samples", "functions");
            if (Directory.Exists(fallback))
            {
                return fallback;
            }
        }
        return null;
    }
    private sealed record FunctionSample
    {
        public string Id { get; init; } = string.Empty;
        public string Name { get; init; } = string.Empty;
        public string? Description { get; init; }
        public Dictionary<string, string>? Metadata { get; init; }
    }
}
