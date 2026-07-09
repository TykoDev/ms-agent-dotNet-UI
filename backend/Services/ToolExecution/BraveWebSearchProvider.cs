using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Backend.Services.ToolExecution;

public sealed class BraveWebSearchProvider : IWebSearchProvider
{
    private readonly ILogger<BraveWebSearchProvider> _logger;
    private readonly IHttpClientFactory _httpFactory;
    private readonly string _endpoint;
    private readonly string _apiKey;
    private readonly string _country;
    private readonly string _searchLang;
    private readonly string _uiLang;
    private readonly string _safeSearch; // off|moderate|strict

    public BraveWebSearchProvider(IConfiguration config, IHttpClientFactory httpFactory, ILogger<BraveWebSearchProvider> logger)
    {
        _logger = logger;
        _httpFactory = httpFactory;
        _endpoint = config["Search:Brave:Endpoint"] ?? "https://api.search.brave.com/res/v1/web/search";
        _apiKey = config["Search:Brave:ApiKey"] ?? string.Empty;
        _country = config["Search:Brave:Country"] ?? "us";
        _searchLang = config["Search:Brave:SearchLang"] ?? "en";
        _uiLang = config["Search:Brave:UILang"] ?? "en";
        _safeSearch = config["Search:Brave:SafeSearch"] ?? "moderate";
    }

    public async Task<IReadOnlyList<WebSearchResult>> SearchAsync(string query, int count, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(_endpoint) || string.IsNullOrWhiteSpace(_apiKey))
        {
            _logger.LogWarning("Brave search not configured; returning empty results.");
            return Array.Empty<WebSearchResult>();
        }

        var uriBuilder = new UriBuilder(_endpoint);
        var qp = new List<string>
        {
            $"q={Uri.EscapeDataString(query)}",
            $"count={Math.Clamp(count, 1, 10)}",
            $"country={Uri.EscapeDataString(_country)}",
            $"search_lang={Uri.EscapeDataString(_searchLang)}",
            $"ui_lang={Uri.EscapeDataString(_uiLang)}",
            $"safesearch={Uri.EscapeDataString(_safeSearch)}"
        };
        uriBuilder.Query = string.Join("&", qp);

        using var req = new HttpRequestMessage(HttpMethod.Get, uriBuilder.Uri);
        // Required subscription token header for Brave API
        req.Headers.Add("X-Subscription-Token", _apiKey);
        // Be explicit about accepted response and user agent to avoid 4xx due to missing headers
        req.Headers.Accept.ParseAdd("application/json");
        req.Headers.UserAgent.ParseAdd("NetAgentDevUI/1.0 (+https://localhost)");

        var client = _httpFactory.CreateClient();
        using var res = await client.SendAsync(req, ct);

        if (!res.IsSuccessStatusCode)
        {
            string body = string.Empty;
            try
            {
                body = await res.Content.ReadAsStringAsync(ct);
            }
            catch { /* ignore body read errors */ }
            _logger.LogWarning("Brave search request failed: {StatusCode} {Reason}. Body: {Body}", (int)res.StatusCode, res.ReasonPhrase, body);
            // Gracefully return empty to avoid crashing tool execution
            return Array.Empty<WebSearchResult>();
        }

        using var stream = await res.Content.ReadAsStreamAsync(ct);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);

        var root = doc.RootElement;
        // Brave format: { "web": { "results": [ { "title", "url", "description" } ] } }
        if (!root.TryGetProperty("web", out var web) || !web.TryGetProperty("results", out var resultsArray))
        {
            return Array.Empty<WebSearchResult>();
        }

        var list = new List<WebSearchResult>();
        foreach (var item in resultsArray.EnumerateArray())
        {
            var title = item.TryGetProperty("title", out var t) ? t.GetString() ?? string.Empty : string.Empty;
            var url = item.TryGetProperty("url", out var u) ? u.GetString() ?? string.Empty : string.Empty;
            var snippet = item.TryGetProperty("description", out var d) ? d.GetString() ?? string.Empty : string.Empty;
            if (!string.IsNullOrWhiteSpace(url))
            {
                list.Add(new WebSearchResult(title, url, snippet));
            }
        }

        return list;
    }
}

public sealed class ConfigurableWebSearchProvider : IWebSearchProvider
{
    private readonly ILogger<ConfigurableWebSearchProvider> _logger;
    private readonly IWebSearchProvider _bing;
    private readonly IWebSearchProvider _brave;
    private readonly IExecutorConfigService _config;

    public ConfigurableWebSearchProvider(
        IWebSearchProvider bing,
        BraveWebSearchProvider brave,
        IExecutorConfigService config,
        ILogger<ConfigurableWebSearchProvider> logger)
    {
        _bing = bing;
        _brave = brave;
        _config = config;
        _logger = logger;
    }

    public async Task<IReadOnlyList<WebSearchResult>> SearchAsync(string query, int count, CancellationToken ct)
    {
        var cfg = _config.GetConfigForTool("search");
        var useBing = cfg.SelectedProviders.Contains("bing", StringComparer.OrdinalIgnoreCase);
        var useBrave = cfg.SelectedProviders.Contains("brave", StringComparer.OrdinalIgnoreCase);

        if (cfg.Mode.Equals("parallel", StringComparison.OrdinalIgnoreCase) && useBing && useBrave)
        {
            // Run both and merge results, tolerating failures from either provider
            async Task<IReadOnlyList<WebSearchResult>> Safe(Func<Task<IReadOnlyList<WebSearchResult>>> f, string name)
            {
                try
                {
                    return await f();
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Web search provider {Provider} failed; continuing with available results.", name);
                    return Array.Empty<WebSearchResult>();
                }
            }

            var tBing = Safe(() => _bing.SearchAsync(query, count, ct), "bing");
            var tBrave = Safe(() => _brave.SearchAsync(query, count, ct), "brave");
            await Task.WhenAll(tBing, tBrave);

            var merged = tBing.Result.Concat(tBrave.Result)
                .GroupBy(r => r.Url, StringComparer.OrdinalIgnoreCase)
                .Select(g => g.First())
                .Take(count)
                .ToList();
            return merged;
        }

        if (useBrave)
        {
            try
            {
                return await _brave.SearchAsync(query, count, ct);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Brave provider failed; falling back to Bing/empty.");
                // Fall through to Bing, which will return empty if not configured
            }
        }

        // Default to Bing
        try
        {
            return await _bing.SearchAsync(query, count, ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Bing provider failed; returning empty results.");
            return Array.Empty<WebSearchResult>();
        }
    }
}
