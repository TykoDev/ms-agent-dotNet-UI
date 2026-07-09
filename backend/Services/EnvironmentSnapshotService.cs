using System;
using System.Linq;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Backend.Models;

namespace Backend.Services;

public class EnvironmentSnapshotService : IEnvironmentSnapshot
{
    private readonly IAgentRegistry _agentRegistry;
    private readonly IToolCatalog _toolCatalog;
    private readonly IWorkflowCatalog _workflowCatalog;
    private readonly IConfiguration _configuration;
    private readonly ILogger<EnvironmentSnapshotService> _logger;

    public EnvironmentSnapshotService(
        IAgentRegistry agentRegistry,
        IToolCatalog toolCatalog,
        IWorkflowCatalog workflowCatalog,
        IConfiguration configuration,
        ILogger<EnvironmentSnapshotService> logger)
    {
        _agentRegistry = agentRegistry;
        _toolCatalog = toolCatalog;
        _workflowCatalog = workflowCatalog;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<EnvironmentSummary> CaptureAsync(CancellationToken ct)
    {
        try
        {
            var agents = await _agentRegistry.GetAllAsync(ct);
            var tools = await _toolCatalog.GetAllAsync(ct);
            var workflows = await _workflowCatalog.GetAsync(ct);

            var toolCount = tools.Count;

            var azureEnabled = _configuration.GetValue("AzureAI:Enabled", false);
            var envVars = new List<EnvVarInfo>();

            // Helper local function to add an env var entry with optional masking
            static string? Mask(string? value, bool isSecret)
                => string.IsNullOrEmpty(value) ? null : (isSecret ? new string('•', Math.Min(8, value!.Length)) : value);

            void AddVar(string name, string? value, bool isSecret, string source)
            {
                envVars.Add(new EnvVarInfo
                {
                    Name = name,
                    Value = Mask(value, isSecret),
                    IsSecret = isSecret,
                    Source = source
                });
            }

            // Known config keys – show values (masked where sensitive)
            AddVar("AzureAI__Enabled", azureEnabled ? "true" : "false", false, "config");
            AddVar("AzureAI__Endpoint", _configuration["AzureAI:Endpoint"], false, "config");
            AddVar("AzureAI__Model", _configuration["AzureAI:Model"], false, "config");
            AddVar("AzureAI__ApiKey", _configuration["AzureAI:ApiKey"], true, "config");

            // Optional: Search and KB providers
            AddVar("Search__Bing__Endpoint", _configuration["Search:Bing:Endpoint"], false, "config");
            AddVar("Search__Bing__ApiKey", _configuration["Search:Bing:ApiKey"], true, "config");
            // Brave Search
            AddVar("Search__Brave__Endpoint", _configuration["Search:Brave:Endpoint"], false, "config");
            AddVar("Search__Brave__ApiKey", _configuration["Search:Brave:ApiKey"], true, "config");
            AddVar("Search__Brave__Country", _configuration["Search:Brave:Country"], false, "config");
            AddVar("Search__Brave__SearchLang", _configuration["Search:Brave:SearchLang"], false, "config");
            AddVar("Search__Brave__UILang", _configuration["Search:Brave:UILang"], false, "config");
            AddVar("Search__Brave__SafeSearch", _configuration["Search:Brave:SafeSearch"], false, "config");
            AddVar("Search__Brave__DefaultCount", _configuration["Search:Brave:DefaultCount"], false, "config");
            AddVar("KnowledgeBase__AzureAISearch__Endpoint", _configuration["KnowledgeBase:AzureAISearch:Endpoint"], false, "config");
            AddVar("KnowledgeBase__AzureAISearch__ApiKey", _configuration["KnowledgeBase:AzureAISearch:ApiKey"], true, "config");
            AddVar("KnowledgeBase__AzureAISearch__Index", _configuration["KnowledgeBase:AzureAISearch:Index"], false, "config");

            return new EnvironmentSummary
            {
                AzureEnabled = azureEnabled,
                AzureEndpoint = azureEnabled ? _configuration["AzureAI:Endpoint"] : null,
                AzureModel = azureEnabled ? _configuration["AzureAI:Model"] : null,
                AgentCount = agents.Count,
                ToolCount = toolCount,
                WorkflowCount = workflows.Templates.Count,
                GeneratedAt = DateTimeOffset.UtcNow,
                AgentIds = agents.Select(agent => agent.Id).ToArray(),
                WorkflowIds = workflows.Templates.Select(template => template.Id).ToArray(),
                ToolIds = tools.Select(tool => tool.Id).ToArray(),
                EnvVars = envVars,
                Agents = agents.Select(a => new AgentInfo
                {
                    Id = a.Id,
                    Name = a.Name,
                    Description = a.Description,
                    RuntimeKind = a.RuntimeKind,
                    ToolCount = a.Tools.Count,
                    WorkflowCount = a.Workflows.Count
                }).ToArray(),
                Tools = tools.Select(t => new ToolInfo
                {
                    Id = t.Id,
                    Name = t.Name,
                    Category = t.Category,
                    Description = t.Description
                }).ToArray(),
                Workflows = workflows.Templates.Select(w => new WorkflowInfo
                {
                    Id = w.Id,
                    Name = w.Name,
                    Category = w.Category
                }).ToArray()
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to capture environment snapshot");
            throw;
        }
    }
}
