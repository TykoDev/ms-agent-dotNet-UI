using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Backend.Services.ToolExecution;

public interface IKnowledgeBaseProvider
{
    Task<IReadOnlyList<KbResult>> QueryAsync(string query, int topK, CancellationToken ct);
}

public sealed record KbResult(string SourceId, string Title, string Url, string Chunk, double? Score);

// Minimal Azure AI Search REST provider (text search). For semantic/vector search, extend as needed.
public sealed class AzureAISearchProvider : IKnowledgeBaseProvider
{
    private readonly ILogger<AzureAISearchProvider> _logger;
    private readonly string _endpoint;
    private readonly string _apiKey;
    private readonly string _index;
    private readonly IHttpClientFactory _httpFactory;

    public AzureAISearchProvider(IConfiguration config, IHttpClientFactory httpFactory, ILogger<AzureAISearchProvider> logger)
    {
        _logger = logger;
        _httpFactory = httpFactory;
        _endpoint = config["KnowledgeBase:AzureAISearch:Endpoint"] ?? string.Empty;
        _apiKey = config["KnowledgeBase:AzureAISearch:ApiKey"] ?? string.Empty;
        _index = config["KnowledgeBase:AzureAISearch:Index"] ?? string.Empty;
    }

    public async Task<IReadOnlyList<KbResult>> QueryAsync(string query, int topK, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(_endpoint) || string.IsNullOrWhiteSpace(_apiKey) || string.IsNullOrWhiteSpace(_index))
        {
            _logger.LogWarning("Azure AI Search not configured; returning empty KB results.");
            return Array.Empty<KbResult>();
        }

        // Use latest stable API version
        var uri = new Uri($"{_endpoint.TrimEnd('/')}/indexes/{_index}/docs/search?api-version=2024-07-01");
        using var req = new HttpRequestMessage(HttpMethod.Post, uri);
        req.Headers.Add("api-key", _apiKey);
        var payload = new
        {
            search = query,
            top = Math.Clamp(topK, 1, 10)
        };
        req.Content = JsonContent.Create(payload);

        var client = _httpFactory.CreateClient();
        using var res = await client.SendAsync(req, ct);
        res.EnsureSuccessStatusCode();
        using var stream = await res.Content.ReadAsStreamAsync(ct);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
        var root = doc.RootElement;
        if (!root.TryGetProperty("value", out var value))
        {
            return Array.Empty<KbResult>();
        }

        var list = new List<KbResult>();
        foreach (var item in value.EnumerateArray())
        {
            string id = item.TryGetProperty("id", out var v) ? v.GetString() ?? string.Empty : string.Empty;
            string title = item.TryGetProperty("title", out var t) ? t.GetString() ?? string.Empty : string.Empty;
            string url = item.TryGetProperty("url", out var u) ? u.GetString() ?? string.Empty : string.Empty;
            string chunk = item.TryGetProperty("content", out var c) ? c.GetString() ?? string.Empty : string.Empty;
            double? score = item.TryGetProperty("@search.score", out var sc) && sc.ValueKind == JsonValueKind.Number ? sc.GetDouble() : null;
            list.Add(new KbResult(id, title, url, chunk, score));
        }

        return list;
    }
}

public sealed class KnowledgeBaseToolExecutor : IToolExecutor
{
    private readonly IKnowledgeBaseProvider _provider;
    public string Name => "knowledge-base";

    public KnowledgeBaseToolExecutor(IKnowledgeBaseProvider provider)
    {
        _provider = provider;
    }

    public async Task<ToolResult> ExecuteAsync(ToolCall call, CancellationToken ct)
    {
        var args = call.Arguments;
        var query = args.TryGetProperty("query", out var q) ? q.GetString() ?? string.Empty : string.Empty;
        var topK = args.TryGetProperty("topK", out var k) && k.ValueKind == JsonValueKind.Number ? Math.Clamp(k.GetInt32(), 1, 10) : 5;
        if (string.IsNullOrWhiteSpace(query))
        {
            return new ToolResult(Name, new { error = "query is required" });
        }

        var results = await _provider.QueryAsync(query, topK, ct);
        return new ToolResult(Name, new { results });
    }
}
