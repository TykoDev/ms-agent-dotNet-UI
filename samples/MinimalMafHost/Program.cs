using System.Runtime.CompilerServices;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using NetAgentDevUI;

// Minimal Microsoft Agent Framework host demonstrating the NetAgentDevUI drop-in story:
// register AIAgents the normal way, then two lines light up the dev UI at /dev-ui.
// Runs with ZERO configuration — the echo chat client streams locally, no model endpoint needed.

var builder = WebApplication.CreateBuilder(args);

// A host's usual MAF setup: keyed AIAgent registrations (the AddAIAgent hosting convention).
builder.Services.AddKeyedSingleton<AIAgent>("echo", (sp, _) =>
    new ChatClientAgent(
        new StreamingEchoChatClient(),
        instructions: "You echo what the user says, one word at a time.",
        name: "Echo",
        description: "Zero-config sample agent that streams the user's message back."));

builder.Services.AddKeyedSingleton<AIAgent>("shouty", (sp, _) =>
    new ChatClientAgent(
        new StreamingEchoChatClient(upperCase: true),
        instructions: "You echo what the user says, loudly.",
        name: "Shouty Echo",
        description: "Like Echo, but with conviction."));

// The drop-in — line one:
builder.Services.AddAgentDevUI();

var app = builder.Build();

// The drop-in — line two. Add .RequireAuthorization(...) here when exposing beyond localhost.
app.MapAgentDevUI("/dev-ui");

app.MapGet("/", () => Results.Redirect("/dev-ui"));

app.Run();

/// <summary>
/// A tiny IChatClient that streams the last user message back word by word. It exists so the
/// sample (and CI smoke tests) exercise the full streaming pipeline — SignalR deltas, sessions,
/// stop — without any model endpoint or API key. Swap in a real client for live responses, e.g.:
///   new AzureOpenAIClient(endpoint, credential).GetChatClient(deployment).AsIChatClient()
/// </summary>
file sealed class StreamingEchoChatClient : IChatClient
{
    private readonly bool _upperCase;

    public StreamingEchoChatClient(bool upperCase = false) => _upperCase = upperCase;

    public async Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        var reply = BuildReply(messages);
        await Task.Yield();
        return new ChatResponse(new ChatMessage(ChatRole.Assistant, reply));
    }

    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        foreach (var word in BuildReply(messages).Split(' '))
        {
            cancellationToken.ThrowIfCancellationRequested();
            await Task.Delay(80, cancellationToken);
            yield return new ChatResponseUpdate(ChatRole.Assistant, word + " ");
        }
    }

    public object? GetService(Type serviceType, object? serviceKey = null) =>
        serviceType.IsInstanceOfType(this) ? this : null;

    public void Dispose()
    {
    }

    private string BuildReply(IEnumerable<ChatMessage> messages)
    {
        var lastUser = messages.LastOrDefault(m => m.Role == ChatRole.User)?.Text ?? "(nothing)";
        var reply = $"You said: {lastUser}";
        return _upperCase ? reply.ToUpperInvariant() : reply;
    }
}
