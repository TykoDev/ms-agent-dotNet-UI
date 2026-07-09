using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Backend.Models;
using Backend.Services;

namespace Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ToolsController : ControllerBase
{
    private readonly IToolCatalog _catalog;
    private readonly IConfiguration _configuration;
    private readonly IToolStateService _state;

    public ToolsController(IToolCatalog catalog, IAgentRegistry registry, IConfiguration configuration, IToolStateService state)
    {
        _catalog = catalog;
        _configuration = configuration;
        _state = state;
    }

    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ToolSummary>>> Get([FromQuery] string? category, CancellationToken ct)
    {
        IReadOnlyList<ToolDefinition> definitions;
        if (!string.IsNullOrWhiteSpace(category))
        {
            definitions = await _catalog.GetByCategoryAsync(category, ct);
        }
        else
        {
            definitions = await _catalog.GetAllAsync(ct);
        }

        var summaries = BuildSummaries(definitions);
        return Ok(summaries);
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ToolSummary>> Post([FromBody] CustomToolRequest request, CancellationToken ct)
    {
        if (request is null)
        {
            return BadRequest("Request body is required.");
        }

        if (string.IsNullOrWhiteSpace(request.Id) || string.IsNullOrWhiteSpace(request.Name))
        {
            return BadRequest("Tool id and name are required.");
        }

        var created = await _catalog.AddCustomToolAsync(request, ct);
        var createdSummary = BuildSummaries(new[] { created }).First();
        return CreatedAtAction(nameof(Get), new { category = createdSummary.Category }, createdSummary);
    }

    public sealed record ToolUpdateRequest
    (
        string Id,
        string? Name,
        string? Description,
        string? Category,
        IReadOnlyDictionary<string, string>? Metadata,
        bool? IsEnabled
    );

    [HttpPut]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ToolSummary>> Put([FromBody] ToolUpdateRequest request, CancellationToken ct)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.Id))
        {
            return BadRequest("Tool id is required.");
        }

        // Only IsEnabled is applied via state for built-ins; metadata/name/category updates are not persisted for built-ins in this in-memory example.
        if (request.IsEnabled is not null)
        {
            _state.SetEnabled(request.Id, request.IsEnabled.Value);
        }

        // No store for editing built-ins; return current snapshot
        var all = await _catalog.GetAllAsync(ct);
        var target = all.FirstOrDefault(t => string.Equals(t.Id, request.Id, StringComparison.OrdinalIgnoreCase));
        if (target is null)
        {
            return BadRequest($"Tool {request.Id} not found.");
        }
        var summary = BuildSummaries(new[] { target }).First();
        return Ok(summary);
    }

    private IReadOnlyList<ToolSummary> BuildSummaries(IReadOnlyList<ToolDefinition> definitions)
    {
        return definitions
            .Select(def =>
            {
                // Base availability from configuration
                var available = def.Id switch
                {
                    "search-bing" => !string.IsNullOrWhiteSpace(_configuration["Search:Bing:Endpoint"]) && !string.IsNullOrWhiteSpace(_configuration["Search:Bing:ApiKey"]),
                    "search-brave" => !string.IsNullOrWhiteSpace(_configuration["Search:Brave:Endpoint"]) && !string.IsNullOrWhiteSpace(_configuration["Search:Brave:ApiKey"]),
                    "knowledge-base" => !string.IsNullOrWhiteSpace(_configuration["KnowledgeBase:AzureAISearch:Endpoint"]) && !string.IsNullOrWhiteSpace(_configuration["KnowledgeBase:AzureAISearch:ApiKey"]) && !string.IsNullOrWhiteSpace(_configuration["KnowledgeBase:AzureAISearch:Index"]),
                    _ => true
                };
                // Apply user override if present
                var overrideEnabled = _state.GetEnabled(def.Id);
                var isEnabled = overrideEnabled ?? available;
                return new ToolSummary(def.Id, def.Name, def.Description, def.Category, def.Metadata, isEnabled);
            })
            .OrderBy(s => s.Category, StringComparer.OrdinalIgnoreCase)
            .ThenBy(s => s.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }
}
