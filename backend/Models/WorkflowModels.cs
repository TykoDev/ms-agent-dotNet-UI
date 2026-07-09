using System.ComponentModel.DataAnnotations;

namespace Backend.Models;

public record WorkflowTemplate
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public string Description { get; init; } = string.Empty;
    public string Category { get; init; } = "templates";
    public string SourcePath { get; init; } = string.Empty;
    public string SourceType { get; init; } = "yaml"; // yaml | csharp | other
    public string? DiagramPath { get; init; }
    public string DiagramType { get; init; } = "mermaid";
    public IReadOnlyList<string> Tags { get; init; } = Array.Empty<string>();
}

public record WorkflowCatalogResponse(IReadOnlyList<WorkflowTemplate> Templates);

public record WorkflowVisualization(
    string Definition,
    string DefinitionType,
    string Diagram,
    string DiagramType,
    IReadOnlyList<string> Tags);

public interface IWorkflowCatalog
{
    Task<WorkflowCatalogResponse> GetAsync(CancellationToken ct);
    Task<WorkflowVisualization?> GetVisualizationAsync(string id, CancellationToken ct);
    Task<WorkflowTemplate> CreateAsync(WorkflowCreateRequest request, CancellationToken ct);
}

public record WorkflowCreateRequest
{
    [Required(AllowEmptyStrings = false)]
    public required string Id { get; init; }

    [Required(AllowEmptyStrings = false)]
    public required string Name { get; init; }
    public string Description { get; init; } = string.Empty;
    public string Category { get; init; } = "custom";
    public string Definition { get; init; } = string.Empty;
    public string DefinitionType { get; init; } = "yaml";
    public string Diagram { get; init; } = string.Empty;
    public string DiagramType { get; init; } = "mermaid";
    public IReadOnlyList<string> Tags { get; init; } = Array.Empty<string>();
}
