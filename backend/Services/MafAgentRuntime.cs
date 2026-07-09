using System.Collections.Concurrent;
using System.Text.Json;
using Backend.Models;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace Backend.Services;

/// <summary>
/// Agent runtime built on the Microsoft Agent Framework (Microsoft.Agents.AI).
/// Each <see cref="AgentDefinition"/> is materialized as a <see cref="ChatClientAgent"/> over the
/// configured <see cref="IChatClient"/>, with the registry's tools exposed as real function tools
/// (<see cref="AIFunction"/>) so the framework's function-calling loop replaces the legacy
/// fenced-```tool``` text protocol. Conversations map to framework <see cref="AgentSession"/>s,
/// so multi-turn context is carried by the framework rather than rebuilt per request.
/// </summary>
public class MafAgentRuntime : IAgentRuntime
{
    private readonly IChatClient _chatClient;
    private readonly ToolExecution.IToolRouter _tools;
    private readonly IToolStateService _toolState;
    private readonly ILoggerFactory _loggerFactory;
    private readonly ILogger<MafAgentRuntime> _logger;

    // ChatClientAgent instances are cheap wrappers over the shared IChatClient, but tool wiring is
    // not free, so cache per agent id and rebuild when the definition instance changes (upsert).
    private readonly ConcurrentDictionary<string, (AgentDefinition Def, ChatClientAgent Agent)> _agents =
        new(StringComparer.OrdinalIgnoreCase);

    // conversationId -> (agentId, session). Sessions carry the framework-managed chat history.
    private readonly ConcurrentDictionary<string, (string AgentId, AgentSession Session)> _sessions =
        new(StringComparer.OrdinalIgnoreCase);

    public MafAgentRuntime(
        IChatClient chatClient,
        ToolExecution.IToolRouter tools,
        IToolStateService toolState,
        ILoggerFactory loggerFactory)
    {
        _chatClient = chatClient;
        _tools = tools;
        _toolState = toolState;
        _loggerFactory = loggerFactory;
        _logger = loggerFactory.CreateLogger<MafAgentRuntime>();
    }

    public string RuntimeKind => AgentRuntimeKinds.Maf;

    public async Task StreamResponseAsync(
        AgentDefinition agent,
        string conversationId,
        string userMessage,
        Func<ChatDelta, Task> onDelta,
        CancellationToken ct)
    {
        var name = string.IsNullOrWhiteSpace(agent.Name) ? agent.Id : agent.Name;
        await onDelta(new ChatDelta(conversationId, ChatDeltaTypes.Started, $"Agent {name} started."));

        try
        {
            var chatAgent = GetOrCreateAgent(agent);
            var session = await GetOrCreateSessionAsync(chatAgent, agent.Id, conversationId, ct);

            // Bind to the base AIAgent overload (session/options optional); function invocation is
            // handled inside the framework, so tool activity arrives as content items in the stream.
            AIAgent runAgent = chatAgent;
            await foreach (var update in runAgent.RunStreamingAsync(userMessage, session, cancellationToken: ct))
            {
                if (update.Contents is not { Count: > 0 })
                {
                    continue;
                }

                foreach (var content in update.Contents)
                {
                    switch (content)
                    {
                        case TextContent text when !string.IsNullOrEmpty(text.Text):
                            await onDelta(new ChatDelta(conversationId, ChatDeltaTypes.Text, text.Text));
                            break;

                        case FunctionCallContent call:
                            await onDelta(new ChatDelta(conversationId, ChatDeltaTypes.ToolCall,
                                JsonSerializer.Serialize(new
                                {
                                    callId = call.CallId,
                                    name = call.Name,
                                    arguments = call.Arguments,
                                })));
                            break;

                        case FunctionResultContent result:
                            await onDelta(new ChatDelta(conversationId, ChatDeltaTypes.ToolResult,
                                JsonSerializer.Serialize(new
                                {
                                    callId = result.CallId,
                                    result = result.Result,
                                })));
                            break;
                    }
                }
            }

            await onDelta(new ChatDelta(conversationId, ChatDeltaTypes.Completed, string.Empty));
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("Streaming cancelled for conversation {ConversationId} and agent {AgentId}",
                conversationId, agent.Id);
            await onDelta(new ChatDelta(conversationId, ChatDeltaTypes.Error, "Streaming cancelled."));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "MAF agent runtime failed for agent {AgentId}", agent.Id);
            await onDelta(new ChatDelta(conversationId, ChatDeltaTypes.Error,
                $"Agent runtime failed: {ex.Message}"));
        }
    }

    private ChatClientAgent GetOrCreateAgent(AgentDefinition definition)
    {
        if (_agents.TryGetValue(definition.Id, out var cached) && ReferenceEquals(cached.Def, definition))
        {
            return cached.Agent;
        }

        var tools = BuildTools(definition);
        var options = new ChatClientAgentOptions
        {
            Id = definition.Id,
            Name = string.IsNullOrWhiteSpace(definition.Name) ? definition.Id : definition.Name,
            Description = definition.Description,
            ChatOptions = new ChatOptions
            {
                Instructions = string.IsNullOrWhiteSpace(definition.SystemInstructions)
                    ? null
                    : definition.SystemInstructions,
                Temperature = (float)definition.Temperature,
                Tools = tools.Count > 0 ? tools : null,
            },
        };

        var agent = new ChatClientAgent(_chatClient, options, _loggerFactory);
        _agents[definition.Id] = (definition, agent);
        _logger.LogInformation("Materialized MAF agent {AgentId} with {ToolCount} function tool(s)",
            definition.Id, tools.Count);
        return agent;
    }

    private async Task<AgentSession> GetOrCreateSessionAsync(
        ChatClientAgent agent, string agentId, string conversationId, CancellationToken ct)
    {
        if (_sessions.TryGetValue(conversationId, out var existing) &&
            string.Equals(existing.AgentId, agentId, StringComparison.OrdinalIgnoreCase))
        {
            return existing.Session;
        }

        // New conversation, or the conversation switched agents: start a fresh framework session.
        var session = await agent.CreateSessionAsync(ct);
        _sessions[conversationId] = (agentId, session);
        return session;
    }

    /// <summary>
    /// Maps the agent's declared tool ids onto real MAF function tools backed by the existing
    /// executor pipeline (search providers, knowledge base, workflow runner, formatter). Tools the
    /// user disabled, and catalog-only custom tools without an executor, are skipped.
    /// </summary>
    private List<AITool> BuildTools(AgentDefinition definition)
    {
        var tools = new List<AITool>();

        foreach (var toolId in definition.Tools.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (_toolState.GetEnabled(toolId) == false)
            {
                continue;
            }

            if (!_tools.TryResolve(toolId, out var executor))
            {
                _logger.LogDebug("Tool {ToolId} has no executor (catalog-only); not exposed to the model.", toolId);
                continue;
            }

            AITool? tool = toolId.ToLowerInvariant() switch
            {
                "search" or "search-bing" or "search-brave" => AIFunctionFactory.Create(
                    (string query, int? topK, CancellationToken ct) =>
                        ExecuteToolAsync(executor, toolId, new { query, topK }, ct),
                    toolId,
                    "Search the web for current information. Returns result items with name, url, and snippet."),

                "knowledge-base" => AIFunctionFactory.Create(
                    (string query, int? topK, CancellationToken ct) =>
                        ExecuteToolAsync(executor, toolId, new { query, topK }, ct),
                    toolId,
                    "Search the configured knowledge base (Azure AI Search) for relevant documents."),

                "run_workflow" => AIFunctionFactory.Create(
                    (string workflowId, string query, CancellationToken ct) =>
                        ExecuteToolAsync(executor, toolId, new { workflowId, query }, ct),
                    toolId,
                    "Run a predefined workflow by id with the given query and return its output packet."),

                "format_web_results" => AIFunctionFactory.Create(
                    (string resultsJson, int? max, CancellationToken ct) =>
                        ExecuteFormatterAsync(executor, resultsJson, max, ct),
                    toolId,
                    "Format raw web/search results (a JSON array or a search payload) into readable markdown with sources."),

                _ => null,
            };

            if (tool is null)
            {
                // Executor exists but has no dedicated signature: expose a generic single-argument form.
                tool = AIFunctionFactory.Create(
                    (string query, CancellationToken ct) =>
                        ExecuteToolAsync(executor, toolId, new { query }, ct),
                    toolId,
                    $"Execute the '{toolId}' tool with a query.");
            }

            tools.Add(tool);
        }

        return tools;
    }

    private async Task<object?> ExecuteToolAsync(
        ToolExecution.IToolExecutor executor, string toolId, object arguments, CancellationToken ct)
    {
        try
        {
            var element = JsonSerializer.SerializeToElement(arguments);
            var result = await executor.ExecuteAsync(new ToolExecution.ToolCall(toolId, element), ct);
            return result.Payload;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            // Fail soft inside a live stream, matching the executor pipeline's own convention.
            _logger.LogWarning(ex, "Tool {ToolId} failed during function invocation.", toolId);
            return new { error = $"Tool '{toolId}' failed: {ex.Message}" };
        }
    }

    private async Task<object?> ExecuteFormatterAsync(
        ToolExecution.IToolExecutor executor, string resultsJson, int? max, CancellationToken ct)
    {
        try
        {
            using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(resultsJson) ? "{}" : resultsJson);
            var root = doc.RootElement;

            // The formatter accepts {results:[...]}, {items:[...]}, {web:[...]} or a raw array.
            var wrapped = root.ValueKind == JsonValueKind.Array
                ? JsonSerializer.SerializeToElement(new { results = root, max })
                : root.Clone();

            var result = await executor.ExecuteAsync(new ToolExecution.ToolCall("format_web_results", wrapped), ct);
            return result.Payload;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (JsonException)
        {
            return new { error = "format_web_results expects valid JSON (an array of results or a search payload)." };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "format_web_results failed during function invocation.");
            return new { error = $"format_web_results failed: {ex.Message}" };
        }
    }
}
