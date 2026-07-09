using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Backend.Models;
using Backend.Services;

namespace Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SettingsController(IEnvironmentSnapshot snapshot) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<EnvironmentSummary>> Get(CancellationToken ct)
    {
        var summary = await snapshot.CaptureAsync(ct);
        return Ok(summary);
    }
}
