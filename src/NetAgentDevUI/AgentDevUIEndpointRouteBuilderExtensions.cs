using Microsoft.Agents.AI;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using NetAgentDevUI.Hubs;
using NetAgentDevUI.Runtime;
using NetAgentDevUI.StaticAssets;

namespace NetAgentDevUI;

public static class AgentDevUIEndpointRouteBuilderExtensions
{
    /// <summary>
    /// Maps the Agent Dev UI under <paramref name="pathPrefix"/>: the embedded SPA, the REST API
    /// ({prefix}/api/...), and the SignalR hub ({prefix}/chathub). Returns a convention builder so
    /// hosts can attach policies to everything at once, e.g. <c>.RequireAuthorization("DevUi")</c>.
    /// </summary>
    public static AgentDevUIConventionBuilder MapAgentDevUI(
        this IEndpointRouteBuilder endpoints,
        string pathPrefix = "/dev-ui")
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        ArgumentException.ThrowIfNullOrWhiteSpace(pathPrefix);
        if (!pathPrefix.StartsWith('/'))
        {
            throw new ArgumentException("pathPrefix must start with '/', e.g. \"/dev-ui\".", nameof(pathPrefix));
        }

        pathPrefix = pathPrefix.TrimEnd('/');
        if (pathPrefix.Length == 0)
        {
            throw new ArgumentException("Mounting at the application root is not supported; use a prefix like \"/dev-ui\".", nameof(pathPrefix));
        }

        var assets = new EmbeddedSpaAssets();
        var group = endpoints.MapGroup(pathPrefix);

        MapApi(group);
        MapSpa(group, assets, pathPrefix);

        // Hubs cannot be mapped inside a route group; map alongside and compose the conventions.
        var hub = endpoints.MapHub<AgentDevUIChatHub>($"{pathPrefix}/chathub");

        return new AgentDevUIConventionBuilder(group, hub);
    }

    private static void MapApi(RouteGroupBuilder group)
    {
        group.MapGet("api/agents", async (IDevUIAgentSource source, CancellationToken ct) =>
            Results.Ok(await source.ListAgentsAsync(ct)));

        group.MapGet("api/capabilities", (IDevUIAgentSource source) =>
        {
            var version = typeof(AIAgent).Assembly.GetName().Version?.ToString(3) ?? "unknown";
            return Results.Ok(new CapabilitiesResponse(
                Chat: true,
                Agents: true,
                AgentEditing: false,
                Tools: false,
                Workflows: false,
                Executors: false,
                Settings: false,
                Runtimes: new[] { "maf" },
                LiveModelConfigured: true,
                Framework: new FrameworkInfo("Microsoft Agent Framework", "Microsoft.Agents.AI", version)));
        });

        group.MapPost("api/chat/{agentId}", async (
            string agentId,
            ChatStartRequest request,
            IDevUIAgentSource source,
            ConversationRunManager runs,
            CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(request?.ConversationId) || string.IsNullOrWhiteSpace(request.UserMessage))
            {
                return Results.BadRequest("conversationId and userMessage are required.");
            }

            var agents = await source.ListAgentsAsync(ct);
            if (!agents.Any(a => string.Equals(a.Id, agentId, StringComparison.OrdinalIgnoreCase)))
            {
                return Results.NotFound($"Agent '{agentId}' is not registered.");
            }

            // 202-and-detach: the stream outlives this request and is cancelled only via /stop.
            runs.Start(agentId, request.ConversationId, request.UserMessage);
            return Results.Accepted(value: new { conversationId = request.ConversationId, status = "started" });
        });

        group.MapPost("api/chat/{conversationId}/stop", (string conversationId, ConversationRunManager runs) =>
            Results.Ok(new { conversationId, stopped = runs.Stop(conversationId) }));
    }

    private static void MapSpa(RouteGroupBuilder group, EmbeddedSpaAssets assets, string pathPrefix)
    {
        group.MapGet("", () => ServeIndex(assets, pathPrefix));

        group.MapGet("{**path}", (string? path) =>
        {
            path ??= string.Empty;

            // Unknown API routes must 404 as API responses, never fall through to the SPA shell.
            if (path.StartsWith("api/", StringComparison.OrdinalIgnoreCase))
            {
                return Results.NotFound();
            }

            if (assets.TryGetFile(path, out var bytes, out var contentType))
            {
                // Vite emits content-hashed filenames under assets/ — safe to cache immutably.
                var headers = path.StartsWith("assets/", StringComparison.OrdinalIgnoreCase)
                    ? "public, max-age=31536000, immutable"
                    : "no-cache";
                return CachedBytes(bytes, contentType, headers);
            }

            // SPA fallback: deep links (/agents, /playground, ...) render the shell.
            return ServeIndex(assets, pathPrefix);
        });
    }

    private static IResult ServeIndex(EmbeddedSpaAssets assets, string pathPrefix)
    {
        if (!assets.HasAssets)
        {
            return Results.Content(
                "Agent Dev UI assets are not embedded in this build of NetAgentDevUI. " +
                "Build the SPA first (pnpm -C frontend install && pnpm -C frontend build), then rebuild/repack. " +
                "The API endpoints under api/ and the chathub hub are still available.",
                "text/plain", statusCode: StatusCodes.Status503ServiceUnavailable);
        }

        return CachedBytes(assets.GetIndexHtml(pathPrefix), "text/html; charset=utf-8", "no-cache");
    }

    private static IResult CachedBytes(byte[] bytes, string contentType, string cacheControl) =>
        new FileWithCacheControlResult(bytes, contentType, cacheControl);

    private sealed class FileWithCacheControlResult : IResult
    {
        private readonly byte[] _bytes;
        private readonly string _contentType;
        private readonly string _cacheControl;

        public FileWithCacheControlResult(byte[] bytes, string contentType, string cacheControl)
        {
            _bytes = bytes;
            _contentType = contentType;
            _cacheControl = cacheControl;
        }

        public async Task ExecuteAsync(HttpContext httpContext)
        {
            httpContext.Response.ContentType = _contentType;
            httpContext.Response.Headers.CacheControl = _cacheControl;
            httpContext.Response.ContentLength = _bytes.Length;
            await httpContext.Response.Body.WriteAsync(_bytes, httpContext.RequestAborted);
        }
    }
}

/// <summary>Applies endpoint conventions to the whole Dev UI surface (API group + hub + SPA).</summary>
public sealed class AgentDevUIConventionBuilder : IEndpointConventionBuilder
{
    private readonly IEndpointConventionBuilder[] _builders;

    internal AgentDevUIConventionBuilder(params IEndpointConventionBuilder[] builders) => _builders = builders;

    public void Add(Action<Microsoft.AspNetCore.Builder.EndpointBuilder> convention)
    {
        foreach (var builder in _builders)
        {
            builder.Add(convention);
        }
    }
}
