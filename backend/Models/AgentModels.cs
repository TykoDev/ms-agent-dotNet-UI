using System.Collections.Concurrent;

namespace Backend.Models;

public static class AgentRuntimeKinds
{
    /// <summary>Microsoft Agent Framework runtime (ChatClientAgent over the configured IChatClient).</summary>
    public const string Maf = "maf";

    /// <summary>Legacy alias kept for definitions created before the MAF migration; resolves to the MAF runtime.</summary>
    public const string Azure = "azure";
}

public record AgentCapability(string Id, string Name, string Description);

public record AgentDefinition
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public string Description { get; init; } = string.Empty;
    public string RuntimeKind { get; init; } = AgentRuntimeKinds.Maf;
    public string SystemInstructions { get; init; } = string.Empty;
    public double Temperature { get; init; } = 0.3;
    public IReadOnlyList<string> Tools { get; init; } = Array.Empty<string>();
    // Optional logical workflows associated with this agent (for display/selection in UI)
    public IReadOnlyList<string> Workflows { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> Files { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> Capabilities { get; init; } = Array.Empty<string>();
}

public record AgentCreateRequest
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public string? Description { get; init; }
    public string RuntimeKind { get; init; } = AgentRuntimeKinds.Maf;
    public string? SystemInstructions { get; init; }
    public double? Temperature { get; init; }
    public IReadOnlyList<string>? Tools { get; init; }
    public IReadOnlyList<string>? Workflows { get; init; }
    public IReadOnlyList<string>? Files { get; init; }
}

public interface IAgentRegistry
{
    Task<IReadOnlyList<AgentDefinition>> GetAllAsync(CancellationToken ct);
    Task<AgentDefinition?> GetByIdAsync(string id, CancellationToken ct);
    Task<AgentDefinition> UpsertAsync(AgentCreateRequest request, CancellationToken ct);
}
