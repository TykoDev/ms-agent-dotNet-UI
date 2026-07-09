using Microsoft.Agents.AI;

namespace NetAgentDevUI;

/// <summary>Configuration for the Agent Dev UI middleware, supplied via AddAgentDevUI(o => ...).</summary>
public sealed class AgentDevUIOptions
{
    internal Dictionary<string, Func<IServiceProvider, AIAgent>> ExplicitAgents { get; } =
        new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// When true (default), agents registered in the host container as keyed <see cref="AIAgent"/>
    /// services (the Microsoft.Agents.AI.Hosting AddAIAgent convention) are discovered automatically.
    /// </summary>
    public bool AutoDiscoverAgents { get; set; } = true;

    /// <summary>
    /// How long an idle conversation keeps its framework session (and thus its chat history)
    /// before it is evicted. Sliding window; default 30 minutes.
    /// </summary>
    public TimeSpan ConversationIdleTimeout { get; set; } = TimeSpan.FromMinutes(30);

    /// <summary>
    /// When true, tool activity is flattened into plain text deltas instead of the structured
    /// toolCall/toolResult delta types (legacy rendering).
    /// </summary>
    public bool InlineToolEventsAsText { get; set; }

    /// <summary>Expose a specific agent instance in the UI. Id defaults to the agent's Name, then Id.</summary>
    public void AddAgent(AIAgent agent, string? id = null)
    {
        ArgumentNullException.ThrowIfNull(agent);
        var key = id ?? agent.Name ?? agent.Id;
        ExplicitAgents[key] = _ => agent;
    }

    /// <summary>Expose an agent resolved lazily from the host container.</summary>
    public void AddAgent(string id, Func<IServiceProvider, AIAgent> factory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentNullException.ThrowIfNull(factory);
        ExplicitAgents[id] = factory;
    }
}
