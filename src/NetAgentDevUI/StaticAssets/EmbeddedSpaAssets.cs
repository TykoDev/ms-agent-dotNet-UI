using System.Collections.Concurrent;
using System.Reflection;
using System.Text;
using Microsoft.AspNetCore.StaticFiles;

namespace NetAgentDevUI.StaticAssets;

/// <summary>
/// Serves the SPA embedded as assembly resources (LogicalName "devui/&lt;path&gt;"). index.html is
/// rewritten once per prefix to inject &lt;base href="{prefix}/"&gt; so the relative-built bundle
/// (vite base './') resolves correctly under any mount path.
/// </summary>
internal sealed class EmbeddedSpaAssets
{
    private const string ResourcePrefix = "devui/";

    private static readonly FileExtensionContentTypeProvider ContentTypes = new();

    private readonly Assembly _assembly = typeof(EmbeddedSpaAssets).Assembly;
    private readonly IReadOnlyDictionary<string, string> _resourceByPath;
    private readonly ConcurrentDictionary<string, byte[]> _fileCache = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, byte[]> _indexByPrefix = new(StringComparer.OrdinalIgnoreCase);

    public EmbeddedSpaAssets()
    {
        // Resource names may carry Windows-style separators from %(RecursiveDir); normalize to '/'.
        _resourceByPath = _assembly.GetManifestResourceNames()
            .Where(n => n.StartsWith(ResourcePrefix, StringComparison.OrdinalIgnoreCase))
            .ToDictionary(
                n => n[ResourcePrefix.Length..].Replace('\\', '/'),
                n => n,
                StringComparer.OrdinalIgnoreCase);
    }

    public bool HasAssets => _resourceByPath.ContainsKey("index.html");

    public bool TryGetFile(string path, out byte[] bytes, out string contentType)
    {
        bytes = Array.Empty<byte>();
        contentType = "application/octet-stream";

        if (!_resourceByPath.TryGetValue(path, out var resourceName))
        {
            return false;
        }

        bytes = _fileCache.GetOrAdd(path, _ => ReadResource(resourceName));
        if (ContentTypes.TryGetContentType(path, out var resolved))
        {
            contentType = resolved;
        }

        return true;
    }

    /// <summary>index.html with &lt;base href="{prefix}/"&gt; injected right after &lt;head&gt;.</summary>
    public byte[] GetIndexHtml(string pathPrefix) =>
        _indexByPrefix.GetOrAdd(pathPrefix, prefix =>
        {
            var raw = Encoding.UTF8.GetString(ReadResource(_resourceByPath["index.html"]));
            var baseTag = $"<base href=\"{prefix}/\">";

            var headIndex = raw.IndexOf("<head>", StringComparison.OrdinalIgnoreCase);
            var rewritten = headIndex >= 0
                ? raw.Insert(headIndex + "<head>".Length, baseTag)
                : baseTag + raw;

            return Encoding.UTF8.GetBytes(rewritten);
        });

    private byte[] ReadResource(string name)
    {
        using var stream = _assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"Embedded resource '{name}' not found.");
        using var ms = new MemoryStream();
        stream.CopyTo(ms);
        return ms.ToArray();
    }
}
