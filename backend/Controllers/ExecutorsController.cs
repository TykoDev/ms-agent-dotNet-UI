using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Backend.Services;
using Backend.Services.ToolExecution;

namespace Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ExecutorsController(IExecutorConfigService config, IEnumerable<IToolExecutor> executors) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public ActionResult<object> Get()
    {
        // Ensure defaults exist for all known executors before returning
        foreach (var ex in executors)
        {
            _ = config.GetConfigForTool(ex.Name);
        }

        return Ok(new { items = config.GetAll(), providers = config.GetProviderOptions() });
    }

    [HttpPut]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public ActionResult Put([FromBody] ExecutorConfig request)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.Tool))
        {
            return BadRequest("Tool is required.");
        }
        config.Upsert(request);
        return NoContent();
    }
}
