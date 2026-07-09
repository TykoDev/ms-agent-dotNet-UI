using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Backend.Models;
using Backend.Services;

namespace Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AgentsController(IAgentRegistry registry) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AgentDefinition>>> Get(CancellationToken ct)
    {
        var agents = await registry.GetAllAsync(ct);
        return Ok(agents);
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<AgentDefinition>> Post([FromBody] AgentCreateRequest request, CancellationToken ct)
    {
        if (request is null)
        {
            return BadRequest("Request body is required.");
        }

        if (string.IsNullOrWhiteSpace(request.Id) || string.IsNullOrWhiteSpace(request.Name))
        {
            return BadRequest("Agent id and name are required.");
        }

        var agent = await registry.UpsertAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { agent.Id }, agent);
    }
}
