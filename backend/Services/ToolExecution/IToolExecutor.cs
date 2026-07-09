using System.Text.Json;
using Backend.Models;

namespace Backend.Services.ToolExecution;

// Represents a tool execution request coming from the model/tool-call loop
public sealed record ToolCall(string Name, JsonElement Arguments);

// Result payload to return back to the model
public sealed record ToolResult(string Name, object Payload);

public interface IToolExecutor
{
    string Name { get; }
    Task<ToolResult> ExecuteAsync(ToolCall call, CancellationToken ct);
}

public interface IToolRouter
{
    bool TryResolve(string name, out IToolExecutor executor);
}
