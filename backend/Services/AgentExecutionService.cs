using System.Collections.Concurrent;
using Backend.Models;

namespace Backend.Services;

public class AgentExecutionService : IAgentService
{
    private readonly IAgentRegistry _registry;
    private readonly ConcurrentDictionary<string, IAgentRuntime> _runtimeIndex;
    private readonly ILogger<AgentExecutionService> _logger;
    private readonly ConcurrentDictionary<string, CancellationTokenSource> _conversationCts = new(StringComparer.OrdinalIgnoreCase);

    public AgentExecutionService(
        IAgentRegistry registry,
        IEnumerable<IAgentRuntime> runtimes,
        ILogger<AgentExecutionService> logger)
    {
        _registry = registry;
        _logger = logger;
        _runtimeIndex = new ConcurrentDictionary<string, IAgentRuntime>(
            runtimes.ToDictionary(static runtime => runtime.RuntimeKind, static runtime => runtime,
            StringComparer.OrdinalIgnoreCase));
    }

    public async Task StreamResponseAsync(
        string agentId,
        string conversationId,
        string userMessage,
        Func<ChatDelta, Task> onDelta,
        CancellationToken ct)
    {
        var agent = await _registry.GetByIdAsync(agentId, ct);
        if (agent is null)
        {
            _logger.LogWarning("Agent {AgentId} was not found; emitting error delta", agentId);
            await onDelta(new ChatDelta(conversationId, ChatDeltaTypes.Error, $"Agent '{agentId}' is not registered."));
            return;
        }

        if (string.IsNullOrWhiteSpace(agent.RuntimeKind))
        {
            _logger.LogWarning("Agent {AgentId} does not specify a runtime; defaulting to MAF", agentId);
            agent = agent with { RuntimeKind = AgentRuntimeKinds.Maf };
        }

        var runtime = ResolveRuntime(agent.RuntimeKind);
        _logger.LogInformation("Dispatching conversation {ConversationId} for agent {AgentId} to runtime {RuntimeKind}",
            conversationId, agentId, runtime.RuntimeKind);

        try
        {
            await runtime.StreamResponseAsync(agent, conversationId, userMessage, onDelta, ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Agent runtime {RuntimeKind} failed for agent {AgentId}", runtime.RuntimeKind, agentId);
            await onDelta(new ChatDelta(conversationId, ChatDeltaTypes.Error,
                "The agent runtime encountered an error. Check logs for details."));
        }
    }

    public Task StartStreamAsync(
        string agentId,
        string conversationId,
        string userMessage,
        Func<ChatDelta, Task> onDelta,
        CancellationToken ct)
    {
        // Cancel any prior stream for this conversation
        if (_conversationCts.TryRemove(conversationId, out var prior))
        {
            try { prior.Cancel(); prior.Dispose(); } catch { }
        }

        var linked = CancellationTokenSource.CreateLinkedTokenSource(ct);
        _conversationCts[conversationId] = linked;

        _ = Task.Run(async () =>
        {
            try
            {
                await StreamResponseAsync(agentId, conversationId, userMessage, onDelta, linked.Token);
            }
            catch (OperationCanceledException)
            {
                // Best-effort notify client that generation was stopped
                try { await onDelta(new ChatDelta(conversationId, ChatDeltaTypes.Error, "Generation stopped.")); } catch { }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Background stream failed for {ConversationId}", conversationId);
                try { await onDelta(new ChatDelta(conversationId, ChatDeltaTypes.Error, "Background stream failed.")); } catch { }
            }
            finally
            {
                _conversationCts.TryRemove(conversationId, out _);
                linked.Dispose();
            }
        }, CancellationToken.None);

        return Task.CompletedTask;
    }

    public Task<bool> StopAsync(string conversationId)
    {
        if (_conversationCts.TryRemove(conversationId, out var cts))
        {
            try { cts.Cancel(); } catch { }
            cts.Dispose();
            _logger.LogInformation("Stop requested for conversation {ConversationId}", conversationId);
            return Task.FromResult(true);
        }

        return Task.FromResult(false);
    }

    private IAgentRuntime ResolveRuntime(string? runtimeKind)
    {
        if (!string.IsNullOrWhiteSpace(runtimeKind) &&
            _runtimeIndex.TryGetValue(runtimeKind, out var runtime))
        {
            return runtime;
        }

        // Definitions created before the MAF migration may still carry the legacy "azure" kind;
        // fall back to the default runtime instead of failing the conversation.
        if (_runtimeIndex.TryGetValue(AgentRuntimeKinds.Maf, out var fallback))
        {
            _logger.LogWarning("No runtime registered for kind '{RuntimeKind}'; falling back to '{Fallback}'.",
                runtimeKind, fallback.RuntimeKind);
            return fallback;
        }

        throw new InvalidOperationException("No agent runtime registered for the requested agent.");
    }
}
