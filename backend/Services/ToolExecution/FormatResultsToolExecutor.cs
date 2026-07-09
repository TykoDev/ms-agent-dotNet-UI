using System.Text;
using System.Text.Json;

namespace Backend.Services.ToolExecution;

public sealed class FormatResultsToolExecutor : IToolExecutor
{
    public string Name => "format_web_results";

    public Task<ToolResult> ExecuteAsync(ToolCall call, CancellationToken ct)
    {
        var args = call.Arguments;

        // Accept either { results: [...] } or a raw array in `items`
        IReadOnlyList<JsonElement> items = Array.Empty<JsonElement>();

        if (args.ValueKind == JsonValueKind.Object)
        {
            if (args.TryGetProperty("results", out var res) && res.ValueKind == JsonValueKind.Array)
            {
                items = res.EnumerateArray().ToArray();
            }
            else if (args.TryGetProperty("items", out var arr) && arr.ValueKind == JsonValueKind.Array)
            {
                items = arr.EnumerateArray().ToArray();
            }
            else if (args.TryGetProperty("web", out var web) && web.ValueKind == JsonValueKind.Array)
            {
                items = web.EnumerateArray().ToArray();
            }
        }
        else if (args.ValueKind == JsonValueKind.Array)
        {
            items = args.EnumerateArray().ToArray();
        }

        int max = 5;
        if (args.ValueKind == JsonValueKind.Object && args.TryGetProperty("max", out var m) && m.ValueKind == JsonValueKind.Number)
        {
            max = Math.Clamp(m.GetInt32(), 1, 10);
        }

        var md = BuildMarkdown(items, max);
        return Task.FromResult(new ToolResult(Name, new { markdown = md }));
    }

    private static string BuildMarkdown(IReadOnlyList<JsonElement> items, int max)
    {
        if (items.Count == 0) return "No results to format.";

        static string GetString(JsonElement el, string p1, string p2)
            => el.TryGetProperty(p1, out var v1) && v1.ValueKind == JsonValueKind.String
                ? v1.GetString() ?? string.Empty
                : (el.TryGetProperty(p2, out var v2) && v2.ValueKind == JsonValueKind.String
                    ? v2.GetString() ?? string.Empty
                    : string.Empty);

        static string StripTags(string s)
        {
            var span = s.AsSpan();
            var sb = new StringBuilder(s.Length);
            bool inTag = false;
            for (int i = 0; i < span.Length; i++)
            {
                var ch = span[i];
                if (ch == '<') { inTag = true; continue; }
                if (ch == '>' && inTag) { inTag = false; continue; }
                if (!inTag) sb.Append(ch);
            }
            return sb.ToString();
        }

        var lines = new List<string>();
        int count = 0;
        foreach (var item in items)
        {
            if (count >= max) break;
            var title = GetString(item, "Title", "title");
            var url = GetString(item, "Url", "url");
            var snippet = GetString(item, "Snippet", "description");
            if (string.IsNullOrWhiteSpace(url)) continue;

            var cleanSnippet = StripTags(snippet).Trim();
            if (cleanSnippet.Length > 220) cleanSnippet = cleanSnippet[..217] + "...";

            var line = string.IsNullOrWhiteSpace(title)
                ? $"- {url}"
                : $"- [{EscapeInline(title)}]({url})";
            if (!string.IsNullOrWhiteSpace(cleanSnippet))
            {
                line += $" — {EscapeInline(cleanSnippet)}";
            }
            lines.Add(line);
            count++;
        }

        if (lines.Count == 0) return "No results to format.";
        var sbOut = new StringBuilder();
        sbOut.AppendLine("<div class=\"web-results\">");
        sbOut.AppendLine("<h3>Top web results</h3>");
        foreach (var l in lines)
        {
            sbOut.AppendLine(l);
        }
        sbOut.AppendLine("</div>");
        return sbOut.ToString();
    }

    private static string EscapeInline(string text)
    {
        // Keep simple: escape brackets to avoid breaking Markdown links
        return text.Replace("[", "\\[").Replace("]", "\\]");
    }
}
