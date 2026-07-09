namespace NetAgentDevUI;

/// <summary>
/// The adapter seam between the Dev UI endpoints and the host's agents. The default implementation
/// (<see cref="Runtime.MafAgentSource"/>) surfaces Microsoft Agent Framework <c>AIAgent</c>s from
/// the host container; replace it (register your own before AddAgentDevUI) to surface anything else.
/// </summary>
public interface IDevUIAgentSource
{
    ValueTask<IReadOnlyList<DevUIAgentDescriptor>> ListAgentsAsync(CancellationToken ct);

    /// <summary>
    /// Runs one turn of the given conversation and yields content deltas (text/toolCall/toolResult).
    /// Lifecycle deltas (started/completed/error) are added by the run manager, not the source.
    /// </summary>
    IAsyncEnumerable<ChatDelta> RunStreamingAsync(
        string agentId,
        string conversationId,
        string userMessage,
        CancellationToken ct);
}
