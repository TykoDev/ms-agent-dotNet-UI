using System.Runtime.CompilerServices;
using System.Text.Json;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace NetAgentDevUI.Runtime;

/// <summary>
/// Default <see cref="IDevUIAgentSource"/> over Microsoft Agent Framework agents. Merges agents
/// registered explicitly via <see cref="AgentDevUIOptions.AddAgent(AIAgent, string?)"/> with keyed
/// <see cref="AIAgent"/> services discovered from the host container (the AddAIAgent hosting
/// convention). Conversations map to framework <see cref="AgentSession"/>s held in a sliding-window
/// memory cache so multi-turn context survives across requests but idle conversations expire.
/// </summary>
internal sealed class MafAgentSource : IDevUIAgentSource
{
    private readonly IServiceProvider _provider;
    private readonly AgentDevUIOptions _options;
    private readonly KeyedAgentRegistrationSnapshot _snapshot;
    private readonly IMemoryCache _sessions;
    private readonly ILogger<MafAgentSource> _logger;

    // Frozen on first access: by then the container is built and all AddAIAgent calls have run.
    private readonly Lazy<IReadOnlyDictionary<string, AIAgent>> _agents;

    public MafAgentSource(
        IServiceProvider provider,
        AgentDevUIOptions options,
        KeyedAgentRegistrationSnapshot snapshot,
        IMemoryCache sessions,
        ILogger<MafAgentSource> logger)
    {
        _provider = provider;
        _options = options;
        _snapshot = snapshot;
        _sessions = sessions;
        _logger = logger;
        _agents = new Lazy<IReadOnlyDictionary<string, AIAgent>>(ResolveAgents,
            LazyThreadSafetyMode.ExecutionAndPublication);
    }

    public ValueTask<IReadOnlyList<DevUIAgentDescriptor>> ListAgentsAsync(CancellationToken ct)
    {
        var list = _agents.Value
            .Select(kvp => new DevUIAgentDescriptor(
                kvp.Key,
                string.IsNullOrWhiteSpace(kvp.Value.Name) ? kvp.Key : kvp.Value.Name!,
                kvp.Value.Description ?? string.Empty))
            .OrderBy(d => d.Id, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return ValueTask.FromResult<IReadOnlyList<DevUIAgentDescriptor>>(list);
    }

    public async IAsyncEnumerable<ChatDelta> RunStreamingAsync(
        string agentId,
        string conversationId,
        string userMessage,
        [EnumeratorCancellation] CancellationToken ct)
    {
        if (!_agents.Value.TryGetValue(agentId, out var agent))
        {
            yield return new ChatDelta(conversationId, ChatDeltaTypes.Error,
                $"Agent '{agentId}' is not registered with the Dev UI.");
            yield break;
        }

        var session = await GetOrCreateSessionAsync(agent, agentId, conversationId, ct);

        await foreach (var update in agent.RunStreamingAsync(userMessage, session, cancellationToken: ct))
        {
            if (update.Contents is not { Count: > 0 })
            {
                continue;
            }

            foreach (var content in update.Contents)
            {
                var delta = Map(conversationId, content);
                if (delta is not null)
                {
                    yield return delta;
                }
            }
        }
    }

    private ChatDelta? Map(string conversationId, AIContent content) => content switch
    {
        TextContent text when !string.IsNullOrEmpty(text.Text)
            => new ChatDelta(conversationId, ChatDeltaTypes.Text, text.Text),

        FunctionCallContent call => _options.InlineToolEventsAsText
            ? new ChatDelta(conversationId, ChatDeltaTypes.Text, $"\n[tool-call:{call.Name}]\n")
            : new ChatDelta(conversationId, ChatDeltaTypes.ToolCall,
                JsonSerializer.Serialize(new { callId = call.CallId, name = call.Name, arguments = call.Arguments })),

        FunctionResultContent result => _options.InlineToolEventsAsText
            ? new ChatDelta(conversationId, ChatDeltaTypes.Text,
                $"\n[tool-result] {JsonSerializer.Serialize(result.Result)}\n")
            : new ChatDelta(conversationId, ChatDeltaTypes.ToolResult,
                JsonSerializer.Serialize(new { callId = result.CallId, result = result.Result })),

        _ => null,
    };

    private async ValueTask<AgentSession> GetOrCreateSessionAsync(
        AIAgent agent, string agentId, string conversationId, CancellationToken ct)
    {
        var cacheKey = $"netagentdevui:session:{conversationId}";
        if (_sessions.TryGetValue(cacheKey, out SessionEntry? entry) && entry is not null &&
            string.Equals(entry.AgentId, agentId, StringComparison.OrdinalIgnoreCase))
        {
            return entry.Session;
        }

        // New conversation, or the conversation switched agents: start a fresh framework session.
        var session = await agent.CreateSessionAsync(ct);
        _sessions.Set(cacheKey, new SessionEntry(agentId, session), new MemoryCacheEntryOptions
        {
            SlidingExpiration = _options.ConversationIdleTimeout,
        });
        return session;
    }

    private IReadOnlyDictionary<string, AIAgent> ResolveAgents()
    {
        var agents = new Dictionary<string, AIAgent>(StringComparer.OrdinalIgnoreCase);

        if (_options.AutoDiscoverAgents)
        {
            foreach (var key in _snapshot.KeyedAgentServiceKeys)
            {
                try
                {
                    var agent = _provider.GetRequiredKeyedService<AIAgent>(key);
                    agents[key.ToString() ?? agent.Id] = agent;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to resolve keyed AIAgent '{Key}'; skipping.", key);
                }
            }
        }

        // Explicit registrations win on id conflicts.
        foreach (var (id, factory) in _options.ExplicitAgents)
        {
            try
            {
                agents[id] = factory(_provider);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to create explicitly registered agent '{Id}'; skipping.", id);
            }
        }

        _logger.LogInformation("Agent Dev UI resolved {Count} agent(s): {Ids}",
            agents.Count, string.Join(", ", agents.Keys));
        return agents;
    }

    private sealed record SessionEntry(string AgentId, AgentSession Session);
}

/// <summary>
/// Captured at AddAgentDevUI time so keyed <see cref="AIAgent"/> registrations can be enumerated
/// lazily after the container is built — call order between AddAIAgent and AddAgentDevUI does not
/// matter because the snapshot holds the live IServiceCollection reference.
/// </summary>
public sealed class KeyedAgentRegistrationSnapshot
{
    private readonly IServiceCollection _services;

    public KeyedAgentRegistrationSnapshot(IServiceCollection services) => _services = services;

    internal IReadOnlyList<object> KeyedAgentServiceKeys =>
        _services
            .Where(d => d.IsKeyedService
                        && d.ServiceType == typeof(AIAgent)
                        && d.ServiceKey is not null
                        && !Equals(d.ServiceKey, KeyedService.AnyKey))
            .Select(d => d.ServiceKey!)
            .Distinct()
            .ToList();
}
