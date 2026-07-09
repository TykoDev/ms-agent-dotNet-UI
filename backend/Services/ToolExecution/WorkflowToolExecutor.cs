using System.Net.Http;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Backend.Models;

namespace Backend.Services.ToolExecution;

public interface IWorkflowRunner
{
    Task<WorkflowRunResult> RunAsync(string workflowId, string userQuery, CancellationToken ct);
}

public sealed record WorkflowRunResult(string WorkflowId, string Query, object Packet);

public sealed class SimpleWorkflowRunner : IWorkflowRunner
{
    private readonly IWebSearchProvider _search;
    private readonly IKnowledgeBaseProvider _kb;
    private readonly HttpClient _http;
    private readonly ILogger<SimpleWorkflowRunner> _logger;

    public SimpleWorkflowRunner(IWebSearchProvider search, IKnowledgeBaseProvider kb, ILogger<SimpleWorkflowRunner> logger)
    {
        _search = search;
        _kb = kb;
        _logger = logger;
        _http = new HttpClient();
        _http.Timeout = TimeSpan.FromSeconds(10);
    }

    public async Task<WorkflowRunResult> RunAsync(string workflowId, string userQuery, CancellationToken ct)
    {
        // 1) search
        var searchResults = await _search.SearchAsync(userQuery, 5, ct);

        // 2) fetch top pages (best-effort, truncate)
        var fetched = new List<object>();
        foreach (var r in searchResults.Take(3))
        {
            try
            {
                using var res = await _http.GetAsync(r.Url, ct);
                if (!res.IsSuccessStatusCode) continue;
                var contentType = res.Content.Headers.ContentType?.MediaType ?? string.Empty;
                if (!contentType.Contains("html", StringComparison.OrdinalIgnoreCase) && !contentType.Contains("text", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                var text = await res.Content.ReadAsStringAsync(ct);
                if (text.Length > 20_000) text = text[..20_000];
                fetched.Add(new { r.Title, r.Url, textSnippet = text });
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "Fetch failed for {Url}", r.Url);
            }
        }

        // 3) knowledge base query
        var kbResults = await _kb.QueryAsync(userQuery, 5, ct);

        // 4) synthesize packet
        var packet = new
        {
            query = userQuery,
            web = searchResults,
            fetched,
            knowledgeBase = kbResults
        };

        return new WorkflowRunResult(workflowId, userQuery, packet);
    }
}

public sealed class RunWorkflowToolExecutor : IToolExecutor
{
    private readonly IWorkflowRunner _runner;
    public string Name => "run_workflow";

    public RunWorkflowToolExecutor(IWorkflowRunner runner)
    {
        _runner = runner;
    }

    public async Task<ToolResult> ExecuteAsync(ToolCall call, CancellationToken ct)
    {
        var args = call.Arguments;
        var workflowId = args.TryGetProperty("workflowId", out var idProp) ? idProp.GetString() ?? string.Empty : string.Empty;
        var query = args.TryGetProperty("query", out var qProp) ? qProp.GetString() ?? string.Empty : string.Empty;
        if (string.IsNullOrWhiteSpace(workflowId))
        {
            return new ToolResult(Name, new { error = "workflowId is required" });
        }
        if (string.IsNullOrWhiteSpace(query))
        {
            return new ToolResult(Name, new { error = "query is required" });
        }

        var result = await _runner.RunAsync(workflowId, query, ct);
        return new ToolResult(Name, new { result.WorkflowId, result.Query, result.Packet });
    }
}
