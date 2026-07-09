using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Backend.Models;

namespace Backend.Services;

public class WorkflowCatalogService : IWorkflowCatalog
{
    private readonly ILogger<WorkflowCatalogService> _logger;
    private readonly string _catalogDirectory;
    private readonly string _catalogPath;
    private readonly ConcurrentDictionary<string, WorkflowTemplate> _templateIndex = new(StringComparer.OrdinalIgnoreCase);
    private readonly SemaphoreSlim _catalogLock = new(1, 1);
    private IReadOnlyList<WorkflowTemplate> _templates = Array.Empty<WorkflowTemplate>();
    private bool _initialized;

    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    public WorkflowCatalogService(IHostEnvironment environment, ILogger<WorkflowCatalogService> logger)
    {
        _logger = logger;
        var primary = Path.Combine(environment.ContentRootPath, "samples", "workflows");
        if (Directory.Exists(primary))
        {
            _catalogDirectory = primary;
        }
        else
        {
            var parent = Directory.GetParent(environment.ContentRootPath)?.FullName ?? environment.ContentRootPath;
            var fallback = Path.GetFullPath(Path.Combine(parent, "samples", "workflows"));
            if (Directory.Exists(fallback))
            {
                try
                {
                    Directory.CreateDirectory(primary);
                    CopyDirectory(fallback, primary);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to copy fallback workflows from {Fallback} to {Primary}", fallback, primary);
                }
                _catalogDirectory = primary;
            }
            else
            {
                // Default to primary even if missing so later creation can establish it
                _catalogDirectory = primary;
            }
        }

        _catalogPath = Path.Combine(_catalogDirectory, "catalog.json");
    }

    public async Task<WorkflowCatalogResponse> GetAsync(CancellationToken ct)
    {
        await EnsureLoadedAsync(ct);
        return new WorkflowCatalogResponse(_templates);
    }

    public async Task<WorkflowVisualization?> GetVisualizationAsync(string id, CancellationToken ct)
    {
        await EnsureLoadedAsync(ct);
        if (!_templateIndex.TryGetValue(id, out var template))
        {
            return null;
        }

        var definition = ReadFileSafe(template.SourcePath);
        if (definition is null)
        {
            return null;
        }

        var diagram = template.DiagramPath is null
            ? BuildDiagramFallback(template)
            : ReadFileSafe(template.DiagramPath) ?? BuildDiagramFallback(template);

        var tags = template.Tags ?? Array.Empty<string>();
        var visualization = new WorkflowVisualization(
            definition,
            template.SourceType,
            diagram ?? string.Empty,
            template.DiagramType,
            tags);

        return visualization;
    }

    public async Task<WorkflowTemplate> CreateAsync(WorkflowCreateRequest request, CancellationToken ct)
    {
        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        var id = request.Id?.Trim();
        var name = request.Name?.Trim();
        if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Workflow id and name are required.");
        }

        await _catalogLock.WaitAsync(ct);
        try
        {
            await EnsureLoadedCoreAsync(ct);
            _initialized = true;

            var sanitized = SanitizeId(id);
            var definitionExtension = ResolveDefinitionExtension(request.DefinitionType);
            var definitionRelative = Path.Combine("definitions", $"{sanitized}.{definitionExtension}");
            var definitionAbsolute = Path.Combine(_catalogDirectory, definitionRelative);
            Directory.CreateDirectory(Path.GetDirectoryName(definitionAbsolute)!);
            await File.WriteAllTextAsync(definitionAbsolute, request.Definition ?? string.Empty, ct);

            string? diagramRelative = null;
            string? diagramAbsolute = null;
            if (!string.IsNullOrWhiteSpace(request.Diagram))
            {
                var diagramExtension = ResolveDiagramExtension(request.DiagramType);
                diagramRelative = Path.Combine("diagrams", $"{sanitized}.{diagramExtension}");
                diagramAbsolute = Path.Combine(_catalogDirectory, diagramRelative);
                Directory.CreateDirectory(Path.GetDirectoryName(diagramAbsolute)!);
                await File.WriteAllTextAsync(diagramAbsolute, request.Diagram, ct);
            }

            var catalogEntry = new WorkflowCatalogEntry
            {
                Id = id,
                Name = name,
                Description = request.Description,
                Category = request.Category,
                DefinitionPath = definitionRelative.Replace(Path.DirectorySeparatorChar, '/'),
                DefinitionType = request.DefinitionType,
                DiagramPath = diagramRelative?.Replace(Path.DirectorySeparatorChar, '/'),
                DiagramType = request.DiagramType,
                Tags = request.Tags?.ToArray()
            };

            await UpsertCatalogEntryAsync(catalogEntry, ct);

            var template = new WorkflowTemplate
            {
                Id = catalogEntry.Id,
                Name = catalogEntry.Name,
                Description = catalogEntry.Description ?? string.Empty,
                Category = catalogEntry.Category ?? "custom",
                SourcePath = definitionAbsolute,
                SourceType = catalogEntry.DefinitionType ?? "yaml",
                DiagramPath = diagramAbsolute,
                DiagramType = catalogEntry.DiagramType ?? "mermaid",
                Tags = catalogEntry.Tags?.Where(static tag => !string.IsNullOrWhiteSpace(tag)).Select(static tag => tag.Trim()).ToArray() ?? Array.Empty<string>()
            };

            _templateIndex[template.Id] = template;
            var list = _templates.ToList();
            var existingIndex = list.FindIndex(item => string.Equals(item.Id, template.Id, StringComparison.OrdinalIgnoreCase));
            if (existingIndex >= 0)
            {
                list[existingIndex] = template;
            }
            else
            {
                list.Add(template);
            }

            list.Sort(CompareTemplates);
            _templates = list;

            return template;
        }
        finally
        {
            _catalogLock.Release();
        }
    }

    private async Task EnsureLoadedAsync(CancellationToken ct)
    {
        if (_initialized)
        {
            return;
        }

        await _catalogLock.WaitAsync(ct);
        try
        {
            if (_initialized)
            {
                return;
            }

            await EnsureLoadedCoreAsync(ct);
            _initialized = true;
        }
        finally
        {
            _catalogLock.Release();
        }
    }

    private async Task EnsureLoadedCoreAsync(CancellationToken ct)
    {
        if (!File.Exists(_catalogPath))
        {
            // In development, it's normal to not have a catalog file yet. Log as information and initialize empty.
            _logger.LogInformation("Workflow catalog file not found at {Path}. Initializing empty catalog. You can create it via the API or by placing a catalog.json in this directory.", _catalogPath);
            _templates = Array.Empty<WorkflowTemplate>();
            _templateIndex.Clear();
            return;
        }

        try
        {
            using var stream = File.OpenRead(_catalogPath);
            var catalog = await JsonSerializer.DeserializeAsync<WorkflowCatalogDocument>(stream, SerializerOptions, ct);
            if (catalog?.Templates is null || catalog.Templates.Count == 0)
            {
                _templates = Array.Empty<WorkflowTemplate>();
                _templateIndex.Clear();
                return;
            }

            var templates = new List<WorkflowTemplate>();
            foreach (var entry in catalog.Templates)
            {
                if (string.IsNullOrWhiteSpace(entry.Id) || string.IsNullOrWhiteSpace(entry.Name))
                {
                    continue;
                }

                var definitionPath = ResolvePath(entry.DefinitionPath);
                if (definitionPath is null)
                {
                    _logger.LogWarning("Workflow {WorkflowId} definition {DefinitionPath} could not be resolved.", entry.Id, entry.DefinitionPath);
                    continue;
                }

                var diagramPath = ResolvePath(entry.DiagramPath);

                var template = new WorkflowTemplate
                {
                    Id = entry.Id.Trim(),
                    Name = entry.Name.Trim(),
                    Description = entry.Description?.Trim() ?? string.Empty,
                    Category = entry.Category ?? "templates",
                    SourcePath = definitionPath,
                    SourceType = entry.DefinitionType ?? "yaml",
                    DiagramPath = diagramPath,
                    DiagramType = entry.DiagramType ?? "mermaid",
                    Tags = entry.Tags?.Where(static tag => !string.IsNullOrWhiteSpace(tag)).Select(static tag => tag.Trim()).ToArray() ?? Array.Empty<string>()
                };

                templates.Add(template);
                _templateIndex[template.Id] = template;
            }

            templates.Sort(CompareTemplates);
            _templates = templates;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load workflow catalog from {Path}", _catalogPath);
            _templates = Array.Empty<WorkflowTemplate>();
            _templateIndex.Clear();
        }
    }

    private static int CompareTemplates(WorkflowTemplate left, WorkflowTemplate right)
    {
        var categoryComparison = string.Compare(left.Category, right.Category, StringComparison.OrdinalIgnoreCase);
        if (categoryComparison != 0)
        {
            return categoryComparison;
        }

        return string.Compare(left.Name, right.Name, StringComparison.OrdinalIgnoreCase);
    }

    private async Task UpsertCatalogEntryAsync(WorkflowCatalogEntry entry, CancellationToken ct)
    {
        Directory.CreateDirectory(_catalogDirectory);

        WorkflowCatalogDocument document;
        if (File.Exists(_catalogPath))
        {
            using var readStream = File.OpenRead(_catalogPath);
            document = await JsonSerializer.DeserializeAsync<WorkflowCatalogDocument>(readStream, SerializerOptions, ct) ?? new WorkflowCatalogDocument();
        }
        else
        {
            document = new WorkflowCatalogDocument();
        }

        var list = document.Templates?.ToList() ?? new List<WorkflowCatalogEntry>();
        var existingIndex = list.FindIndex(item => string.Equals(item.Id, entry.Id, StringComparison.OrdinalIgnoreCase));
        if (existingIndex >= 0)
        {
            list[existingIndex] = entry;
        }
        else
        {
            list.Add(entry);
        }

        list.Sort(static (left, right) =>
        {
            var categoryComparison = string.Compare(left.Category, right.Category, StringComparison.OrdinalIgnoreCase);
            if (categoryComparison != 0)
            {
                return categoryComparison;
            }

            return string.Compare(left.Name, right.Name, StringComparison.OrdinalIgnoreCase);
        });

        using var writeStream = File.Create(_catalogPath);
        var options = new JsonSerializerOptions(SerializerOptions) { WriteIndented = true };
        await JsonSerializer.SerializeAsync(writeStream, new WorkflowCatalogDocument { Templates = list }, options, ct);
        await writeStream.FlushAsync(ct);
    }

    private string? ResolvePath(string? relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
        {
            return null;
        }

        var normalized = relativePath.Replace('/', Path.DirectorySeparatorChar);
        var candidate = Path.Combine(_catalogDirectory, normalized);
        return File.Exists(candidate) ? candidate : null;
    }

    private static string? ReadFileSafe(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        try
        {
            return File.ReadAllText(path);
        }
        catch
        {
            return null;
        }
    }

    private static void CopyDirectory(string sourceDir, string destDir)
    {
        foreach (var dirPath in Directory.GetDirectories(sourceDir, "*", SearchOption.AllDirectories))
        {
            var rel = Path.GetRelativePath(sourceDir, dirPath);
            Directory.CreateDirectory(Path.Combine(destDir, rel));
        }
        foreach (var filePath in Directory.GetFiles(sourceDir, "*", SearchOption.AllDirectories))
        {
            var rel = Path.GetRelativePath(sourceDir, filePath);
            var destPath = Path.Combine(destDir, rel);
            Directory.CreateDirectory(Path.GetDirectoryName(destPath)!);
            File.Copy(filePath, destPath, overwrite: true);
        }
    }

    private string? BuildDiagramFallback(WorkflowTemplate template)
    {
        if (string.Equals(template.SourceType, "yaml", StringComparison.OrdinalIgnoreCase))
        {
            return $"graph TD\n  start((Start)) --> template[{template.Name}]\n  template --> finish((End))";
        }

        if (string.Equals(template.SourceType, "csharp", StringComparison.OrdinalIgnoreCase))
        {
            return $"sequenceDiagram\n  participant Runner\n  participant Workflow\n  Runner->>Workflow: Execute {template.Name}\n  Workflow-->>Runner: Result";
        }

        return null;
    }

    private static string SanitizeId(string id)
    {
        var normalized = id.Trim();
        var builder = new StringBuilder(normalized.Length);
        foreach (var ch in normalized)
        {
            if (char.IsLetterOrDigit(ch))
            {
                builder.Append(char.ToLowerInvariant(ch));
            }
            else if (ch is '-' or '_' or '.')
            {
                builder.Append(ch);
            }
            else if (char.IsWhiteSpace(ch))
            {
                builder.Append('-');
            }
        }

        return builder.Length > 0 ? builder.ToString() : Guid.NewGuid().ToString("n");
    }

    private static string ResolveDefinitionExtension(string? definitionType)
        => definitionType?.ToLowerInvariant() switch
        {
            "json" => "json",
            "csharp" or "cs" => "cs",
            "yaml" or "yml" or null => "yaml",
            _ => "yaml"
        };

    private static string ResolveDiagramExtension(string? diagramType)
        => diagramType?.ToLowerInvariant() switch
        {
            "mermaid" or null => "mmd",
            "plantuml" => "puml",
            _ => "txt"
        };

    private sealed record WorkflowCatalogDocument
    {
        public IReadOnlyList<WorkflowCatalogEntry>? Templates { get; init; }
    }

    private sealed record WorkflowCatalogEntry
    {
        public string Id { get; init; } = string.Empty;
        public string Name { get; init; } = string.Empty;
        public string? Description { get; init; }
        public string? Category { get; init; }
        public string DefinitionPath { get; init; } = string.Empty;
        public string? DefinitionType { get; init; }
        public string? DiagramPath { get; init; }
        public string? DiagramType { get; init; }
        public IReadOnlyList<string>? Tags { get; init; }
    }
}
