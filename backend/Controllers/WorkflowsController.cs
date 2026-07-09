using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Backend.Models;
using Backend.Services;

namespace Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class WorkflowsController(IWorkflowCatalog catalog) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<WorkflowCatalogResponse>> Get(CancellationToken ct)
    {
        var response = await catalog.GetAsync(ct);
        return Ok(response);
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<WorkflowTemplate>> Create([FromBody] WorkflowCreateRequest request, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var template = await catalog.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Visualize), new { id = template.Id }, template);
    }

    // GET /api/workflows/{id}/visualize
    [HttpGet("{id}/visualize")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Visualize(string id, CancellationToken ct)
    {
        var visualization = await catalog.GetVisualizationAsync(id, ct);
        if (visualization is null)
        {
            return NotFound(new { message = $"Workflow '{id}' not found." });
        }

        return Ok(new
        {
            id,
            definition = visualization.Definition,
            definitionType = visualization.DefinitionType,
            diagram = visualization.Diagram,
            diagramType = visualization.DiagramType,
            tags = visualization.Tags
        });
    }
}
