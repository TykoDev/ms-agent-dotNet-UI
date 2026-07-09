using Backend.Models;
using Microsoft.Extensions.Logging;

namespace Backend.Services;

/// <summary>
/// Fallback runtime used when Azure AI is not configured (AzureAI:Enabled=false).
/// Lets the app boot and the UI load out-of-the-box instead of throwing at startup,
/// and returns clear setup guidance when a chat is attempted.
/// </summary>
public class StubAgentRuntime : IAgentRuntime
{
    private readonly ILogger<StubAgentRuntime> _logger;

    public StubAgentRuntime(ILogger<StubAgentRuntime> logger) => _logger = logger;

    public string RuntimeKind => AgentRuntimeKinds.Maf;

    public async Task StreamResponseAsync(
        AgentDefinition agent,
        string conversationId,
        string userMessage,
        Func<ChatDelta, Task> onDelta,
        CancellationToken ct)
    {
        _logger.LogWarning(
            "Chat requested for conversation {ConversationId} but Azure AI is not configured; returning setup guidance.",
            conversationId);

        await onDelta(new ChatDelta(conversationId, ChatDeltaTypes.Error,
            "Azure AI is not configured. Set AzureAI:Enabled=true and provide Endpoint, ApiKey, and Model " +
            "(for example via the AZUREAI__ENDPOINT, AZUREAI__APIKEY, and AZUREAI__MODEL environment variables) to enable chat."));
    }
}
