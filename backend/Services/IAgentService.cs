using Backend.Models;

namespace Backend.Services;

public interface IAgentService
{
    // Legacy synchronous stream (may block until completion)
    Task StreamResponseAsync(
        string agentId,
        string conversationId,
        string userMessage,
        Func<ChatDelta, Task> onDelta,
        CancellationToken ct);

    // Non-blocking start with server-side cancellation support
    Task StartStreamAsync(
        string agentId,
        string conversationId,
        string userMessage,
        Func<ChatDelta, Task> onDelta,
        CancellationToken ct);

    // Request stop for an in-flight conversation
    Task<bool> StopAsync(string conversationId);
}

public interface IAgentRuntime
{
    string RuntimeKind { get; }

    Task StreamResponseAsync(
    AgentDefinition agent,
        string conversationId,
        string userMessage,
        Func<ChatDelta, Task> onDelta,
        CancellationToken ct);
}
