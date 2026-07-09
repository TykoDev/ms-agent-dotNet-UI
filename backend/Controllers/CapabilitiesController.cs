using Backend.Models;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

/// <summary>
/// Capability discovery for the frontend: the SPA calls this once at boot and hides any
/// nav sections / controls the host does not support. The full-featured reference backend
/// enables everything; minimal Microsoft Agent Framework hosts (via the NetAgentDevUI
/// middleware package) typically enable only the core chat + agents surface.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class CapabilitiesController : ControllerBase
{
    private readonly IConfiguration _configuration;

    public CapabilitiesController(IConfiguration configuration) => _configuration = configuration;

    [HttpGet]
    [ProducesResponseType(typeof(CapabilitiesResponse), StatusCodes.Status200OK)]
    public IActionResult Get()
    {
        var mafVersion = typeof(Microsoft.Agents.AI.AIAgent).Assembly.GetName().Version?.ToString(3) ?? "unknown";
        var azureEnabled = _configuration.GetValue("AzureAI:Enabled", false);

        return Ok(new CapabilitiesResponse(
            Chat: true,
            Agents: true,
            AgentEditing: true,
            Tools: true,
            Workflows: true,
            Executors: true,
            Settings: true,
            Runtimes: new[] { AgentRuntimeKinds.Maf },
            LiveModelConfigured: azureEnabled,
            Framework: new FrameworkInfo("Microsoft Agent Framework", "Microsoft.Agents.AI", mafVersion)));
    }
}

public sealed record CapabilitiesResponse(
    bool Chat,
    bool Agents,
    bool AgentEditing,
    bool Tools,
    bool Workflows,
    bool Executors,
    bool Settings,
    IReadOnlyList<string> Runtimes,
    bool LiveModelConfigured,
    FrameworkInfo Framework);

public sealed record FrameworkInfo(string Name, string Package, string Version);
