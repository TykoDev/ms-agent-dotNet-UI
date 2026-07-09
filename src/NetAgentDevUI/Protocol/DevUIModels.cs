namespace NetAgentDevUI;

/// <summary>Request body for POST {prefix}/api/chat/{agentId}.</summary>
public sealed record ChatStartRequest(string ConversationId, string UserMessage);

/// <summary>
/// The streaming wire protocol pushed to SignalR clients as the "ReceiveMessageUpdate" event.
/// Serialized camelCase by the default SignalR JSON protocol: {conversationId, type, content}.
/// </summary>
public sealed record ChatDelta(string ConversationId, string Type, string Content);

/// <summary>Delta type vocabulary understood by the embedded SPA.</summary>
public static class ChatDeltaTypes
{
    public const string Started = "started";
    public const string Text = "text";
    /// <summary>Content is JSON: {callId, name, arguments}.</summary>
    public const string ToolCall = "toolCall";
    /// <summary>Content is JSON: {callId, result}.</summary>
    public const string ToolResult = "toolResult";
    public const string Completed = "completed";
    public const string Error = "error";
}

/// <summary>Agent descriptor returned by GET {prefix}/api/agents.</summary>
public sealed record DevUIAgentDescriptor(
    string Id,
    string Name,
    string Description,
    string RuntimeKind,
    IReadOnlyList<string> Tools,
    IReadOnlyList<string> Workflows,
    IReadOnlyList<string> Capabilities)
{
    public DevUIAgentDescriptor(string id, string name, string description)
        : this(id, name, description, "maf", Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>())
    {
    }
}

/// <summary>
/// Capability discovery contract (GET {prefix}/api/capabilities). The SPA hides nav sections and
/// controls for capabilities the host does not enable; the middleware package exposes the core
/// chat + read-only agents surface.
/// </summary>
public sealed record CapabilitiesResponse(
    bool Chat,
    bool Agents,
    bool AgentEditing,
    bool Tools,
    bool Workflows,
    bool Executors,
    bool Settings,
    IReadOnlyList<string> Runtimes,
    bool LiveModelConfigured,
    FrameworkInfo Framework);

public sealed record FrameworkInfo(string Name, string Package, string Version);
