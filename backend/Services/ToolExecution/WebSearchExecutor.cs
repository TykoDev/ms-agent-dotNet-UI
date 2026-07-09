using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Backend.Services.ToolExecution;

public interface IWebSearchProvider
{
    Task<IReadOnlyList<WebSearchResult>> SearchAsync(string query, int count, CancellationToken ct);
}

public sealed record WebSearchResult(string Title, string Url, string Snippet);

// Minimal Azure Bing Web Search provider
public sealed class BingWebSearchProvider : IWebSearchProvider
{
    private readonly ILogger<BingWebSearchProvider> _logger;
    private readonly string _endpoint;
    private readonly string _apiKey;
    private readonly string _market;
    private readonly string _safeSearch;
    private readonly IHttpClientFactory _httpFactory;

    public BingWebSearchProvider(IConfiguration config, IHttpClientFactory httpFactory, ILogger<BingWebSearchProvider> logger)
    {
        _logger = logger;
        _httpFactory = httpFactory;
        _endpoint = config["Search:Bing:Endpoint"] ?? "https://api.bing.microsoft.com";
        _apiKey = config["Search:Bing:ApiKey"] ?? string.Empty;
        _market = config["Search:Bing:Market"] ?? "en-US";
        _safeSearch = config["Search:Bing:SafeSearch"] ?? "Moderate"; // Off | Moderate | Strict
    }

    public async Task<IReadOnlyList<WebSearchResult>> SearchAsync(string query, int count, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(_endpoint) || string.IsNullOrWhiteSpace(_apiKey))
        {
            _logger.LogWarning("Bing search not configured; returning empty results.");
            return Array.Empty<WebSearchResult>();
        }

        // Support both legacy cognitive endpoints and the unified api.bing.microsoft.com endpoint
        // - Unified: https://api.bing.microsoft.com/v7.0/search
        // - Legacy:  https://api.cognitive.microsoft.com/bing/v7.0/search
        var baseUrl = _endpoint.TrimEnd('/');
        var path = baseUrl.Contains("api.cognitive.microsoft.com", StringComparison.OrdinalIgnoreCase)
            ? "/bing/v7.0/search"
            : "/v7.0/search";

        var uriBuilder = new UriBuilder(baseUrl + path);
        var qp = new List<string>
        {
            $"q={Uri.EscapeDataString(query)}",
            $"count={Math.Clamp(count, 1, 10)}",
            $"mkt={Uri.EscapeDataString(_market)}",
            $"safeSearch={Uri.EscapeDataString(_safeSearch)}"
        };
        uriBuilder.Query = string.Join("&", qp);

        using var req = new HttpRequestMessage(HttpMethod.Get, uriBuilder.Uri);
        req.Headers.Add("Ocp-Apim-Subscription-Key", _apiKey);
        var client = _httpFactory.CreateClient();
        using var res = await client.SendAsync(req, ct);
        res.EnsureSuccessStatusCode();
        using var stream = await res.Content.ReadAsStreamAsync(ct);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);

        var root = doc.RootElement;
        if (!root.TryGetProperty("webPages", out var webPages) || !webPages.TryGetProperty("value", out var value))
        {
            return Array.Empty<WebSearchResult>();
        }

        var list = new List<WebSearchResult>();
        foreach (var item in value.EnumerateArray())
        {
            var name = item.TryGetProperty("name", out var n) ? n.GetString() ?? string.Empty : string.Empty;
            var url = item.TryGetProperty("url", out var u) ? u.GetString() ?? string.Empty : string.Empty;
            var snippet = item.TryGetProperty("snippet", out var s) ? s.GetString() ?? string.Empty : string.Empty;
            if (!string.IsNullOrWhiteSpace(url))
            {
                list.Add(new WebSearchResult(name, url, snippet));
            }
        }

        return list;
    }
}

public sealed class SearchToolExecutor : IToolExecutor
{
    private readonly IWebSearchProvider _provider;
    public string Name => "search";

    public SearchToolExecutor(IWebSearchProvider provider)
    {
        _provider = provider;
    }

    public async Task<ToolResult> ExecuteAsync(ToolCall call, CancellationToken ct)
    {
        var args = call.Arguments;
        var query = args.TryGetProperty("query", out var q) ? q.GetString() ?? string.Empty : string.Empty;
        int ResolveInt(JsonElement el)
            => el.ValueKind == JsonValueKind.Number ? Math.Clamp(el.GetInt32(), 1, 10) : 5;

        // Accept common aliases from various tools/models: topK, num_results, count
    int topK = 5;
    if (args.TryGetProperty("topK", out var k)) topK = ResolveInt(k);
    else if (args.TryGetProperty("num_results", out var n)) topK = ResolveInt(n);
    else if (args.TryGetProperty("count", out var c)) topK = ResolveInt(c);
    else if (args.TryGetProperty("max_results", out var mr)) topK = ResolveInt(mr);
    else if (args.TryGetProperty("limit", out var l)) topK = ResolveInt(l);
    else if (args.TryGetProperty("num", out var num)) topK = ResolveInt(num);

        if (string.IsNullOrWhiteSpace(query))
        {
            return new ToolResult(Name, new { error = "query is required" });
        }

        var results = await _provider.SearchAsync(query, topK, ct);
        return new ToolResult(Name, new { results });
    }
}
