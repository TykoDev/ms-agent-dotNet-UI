using Microsoft.AspNetCore.SignalR;

namespace Backend;

public class ChatHub : Hub
{
    // Server will push message updates to clients subscribed to a conversationId group
    public async Task JoinConversation(string conversationId)
    {
        if (!string.IsNullOrWhiteSpace(conversationId))
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, conversationId);
        }
    }

    public async Task LeaveConversation(string conversationId)
    {
        if (!string.IsNullOrWhiteSpace(conversationId))
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, conversationId);
        }
    }
}