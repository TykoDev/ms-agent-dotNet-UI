using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using Backend.Models;
using Backend.Services;

namespace Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ChatController(IHubContext<ChatHub> hubContext, IAgentService agentService, ILogger<ChatController> logger) : ControllerBase
{
    // POST /api/chat/{agentId}
    [HttpPost("{agentId}")]
    public async Task<IActionResult> StartChat([FromRoute] string agentId, [FromBody] ChatStartRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.ConversationId))
        {
            return BadRequest("ConversationId is required");
        }

        if (string.IsNullOrWhiteSpace(request.UserMessage))
        {
            return BadRequest("UserMessage is required");
        }

        logger.LogInformation("Chat start requested for agent {AgentId} conversation {ConversationId}", agentId, request.ConversationId);
        // Start a non-blocking, fire-and-forget stream that outlives this request (returns 202 immediately).
        // Deliberately NOT tied to HttpContext.RequestAborted: that token is cancelled once this request
        // completes, which would tear down the background generation and SignalR delivery. The stream is
        // cancelled only via the explicit /stop endpoint (StopAsync). CancellationToken.None is intentional.
        await agentService.StartStreamAsync(
            agentId,
            request.ConversationId,
            request.UserMessage,
            async delta => await hubContext.Clients.Group(request.ConversationId)
                .SendAsync("ReceiveMessageUpdate", delta, CancellationToken.None),
            CancellationToken.None);

        return Accepted(new { request.ConversationId, status = "started" });
    }

    // POST /api/chat/{conversationId}/stop
    [HttpPost("{conversationId}/stop")]
    public async Task<IActionResult> Stop([FromRoute] string conversationId)
    {
        var stopped = await agentService.StopAsync(conversationId);
        return Ok(new { conversationId, stopped });
    }
}