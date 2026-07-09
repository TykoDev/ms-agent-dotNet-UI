namespace Backend.Models;

public record ToolDefinition
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public string Description { get; init; } = string.Empty;
    public string Category { get; init; } = "tools"; // single category: tools
    public IReadOnlyDictionary<string, string> Metadata { get; init; } = new Dictionary<string, string>();
}

public record CustomToolRequest
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public string? Description { get; init; }
    public string Category { get; init; } = "tools";
    public Dictionary<string, string>? Metadata { get; init; }
}

public record ToolSummary(
    string Id,
    string Name,
    string Description,
    string Category,
    IReadOnlyDictionary<string, string> Metadata,
    bool IsEnabled);

public interface IToolCatalog
{
    Task<IReadOnlyList<ToolDefinition>> GetByCategoryAsync(string category, CancellationToken ct);
    Task<IReadOnlyList<ToolDefinition>> GetAllAsync(CancellationToken ct);
    Task<ToolDefinition> AddCustomToolAsync(CustomToolRequest request, CancellationToken ct);
}
