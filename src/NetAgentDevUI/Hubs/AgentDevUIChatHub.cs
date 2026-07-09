using Microsoft.AspNetCore.SignalR;

namespace NetAgentDevUI.Hubs;

/// <summary>
/// Streaming hub for the Agent Dev UI. Clients join a group named after their conversation id and
/// receive "ReceiveMessageUpdate" events carrying <see cref="ChatDelta"/> payloads.
/// </summary>
public sealed class AgentDevUIChatHub : Hub
{
    public Task JoinConversation(string conversationId)
        => Groups.AddToGroupAsync(Context.ConnectionId, conversationId);

    public Task LeaveConversation(string conversationId)
        => Groups.RemoveFromGroupAsync(Context.ConnectionId, conversationId);
}
