using System.Collections.Concurrent;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using NetAgentDevUI.Hubs;

namespace NetAgentDevUI.Runtime;

/// <summary>
/// Owns the lifecycle of in-flight conversations: POST chat returns 202 immediately and the stream
/// runs detached (deliberately not tied to the HTTP request's cancellation token), cancellable only
/// via the stop endpoint. Deltas are broadcast to the SignalR group named after the conversation id.
/// </summary>
internal sealed class ConversationRunManager
{
    private readonly IHubContext<AgentDevUIChatHub> _hub;
    private readonly IDevUIAgentSource _source;
    private readonly ILogger<ConversationRunManager> _logger;
    private readonly ConcurrentDictionary<string, CancellationTokenSource> _conversations =
        new(StringComparer.OrdinalIgnoreCase);

    public ConversationRunManager(
        IHubContext<AgentDevUIChatHub> hub,
        IDevUIAgentSource source,
        ILogger<ConversationRunManager> logger)
    {
        _hub = hub;
        _source = source;
        _logger = logger;
    }

    public void Start(string agentId, string conversationId, string userMessage)
    {
        // A new message for an in-flight conversation supersedes the previous stream.
        if (_conversations.TryRemove(conversationId, out var prior))
        {
            try { prior.Cancel(); prior.Dispose(); } catch { /* best effort */ }
        }

        var cts = new CancellationTokenSource();
        _conversations[conversationId] = cts;

        _ = Task.Run(async () =>
        {
            try
            {
                await SendAsync(new ChatDelta(conversationId, ChatDeltaTypes.Started,
                    $"Agent {agentId} started."));

                await foreach (var delta in _source.RunStreamingAsync(agentId, conversationId, userMessage, cts.Token))
                {
                    await SendAsync(delta);
                }

                await SendAsync(new ChatDelta(conversationId, ChatDeltaTypes.Completed, string.Empty));
            }
            catch (OperationCanceledException)
            {
                try { await SendAsync(new ChatDelta(conversationId, ChatDeltaTypes.Error, "Generation stopped.")); }
                catch { /* client may be gone */ }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Agent stream failed for conversation {ConversationId}", conversationId);
                try
                {
                    await SendAsync(new ChatDelta(conversationId, ChatDeltaTypes.Error,
                        $"Agent stream failed: {ex.Message}"));
                }
                catch { /* client may be gone */ }
            }
            finally
            {
                _conversations.TryRemove(conversationId, out _);
                cts.Dispose();
            }
        }, CancellationToken.None);
    }

    public bool Stop(string conversationId)
    {
        if (_conversations.TryRemove(conversationId, out var cts))
        {
            try { cts.Cancel(); } catch { /* already disposed */ }
            _logger.LogInformation("Stop requested for conversation {ConversationId}", conversationId);
            return true;
        }

        return false;
    }

    private Task SendAsync(ChatDelta delta) =>
        _hub.Clients.Group(delta.ConversationId)
            .SendAsync("ReceiveMessageUpdate", delta, CancellationToken.None);
}
