namespace Backend.Models;

public record ChatStartRequest(string ConversationId, string UserMessage);

public record ChatDelta(string ConversationId, string Type, string Content);

public static class ChatDeltaTypes
{
    public const string Started = "started";
    public const string Text = "text";
    // Function-tool activity surfaced by the Microsoft Agent Framework's invocation loop.
    // Content is JSON: toolCall = {callId, name, arguments}, toolResult = {callId, result}.
    public const string ToolCall = "toolCall";
    public const string ToolResult = "toolResult";
    public const string Completed = "completed";
    public const string Error = "error";
}