namespace Backend.Models;

public record EnvironmentSummary
{
    public required bool AzureEnabled { get; init; }
    public string? AzureEndpoint { get; init; }
    public string? AzureModel { get; init; }
    public required int AgentCount { get; init; }
    public required int ToolCount { get; init; }
    public required int WorkflowCount { get; init; }
    public required DateTimeOffset GeneratedAt { get; init; }
    public IReadOnlyList<string> AgentIds { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> WorkflowIds { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> ToolIds { get; init; } = Array.Empty<string>();
    public IReadOnlyList<EnvVarInfo> EnvVars { get; init; } = Array.Empty<EnvVarInfo>();
    // Detailed entries for UI
    public IReadOnlyList<AgentInfo> Agents { get; init; } = Array.Empty<AgentInfo>();
    public IReadOnlyList<ToolInfo> Tools { get; init; } = Array.Empty<ToolInfo>();
    public IReadOnlyList<WorkflowInfo> Workflows { get; init; } = Array.Empty<WorkflowInfo>();
}

public record EnvVarInfo
{
    public required string Name { get; init; }
    public string? Value { get; init; }
    public bool IsSecret { get; init; } = false;
    public string Source { get; init; } = "config"; // config | environment | user-secrets
}

public interface IEnvironmentSnapshot
{
    Task<EnvironmentSummary> CaptureAsync(CancellationToken ct);
}

public record AgentInfo
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public string? Description { get; init; }
    public string RuntimeKind { get; init; } = "azure";
    public int ToolCount { get; init; }
    public int WorkflowCount { get; init; }
}

public record ToolInfo
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public string Category { get; init; } = "tools";
    public string? Description { get; init; }
}

public record WorkflowInfo
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public string Category { get; init; } = "templates";
}
