using System.Collections.Concurrent;
using Backend.Models;

namespace Backend.Services;

public class AgentRegistry : IAgentRegistry
{
    private readonly ConcurrentDictionary<string, AgentDefinition> _agents = new(StringComparer.OrdinalIgnoreCase);
    private readonly ILogger<AgentRegistry> _logger;

    public AgentRegistry(ILogger<AgentRegistry> logger)
    {
        _logger = logger;
    }

    public Task<IReadOnlyList<AgentDefinition>> GetAllAsync(CancellationToken ct)
    {
        IReadOnlyList<AgentDefinition> snapshot = _agents.Values
            .OrderBy(static agent => agent.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        return Task.FromResult(snapshot);
    }

    public Task<AgentDefinition?> GetByIdAsync(string id, CancellationToken ct)
    {
        _agents.TryGetValue(id, out var agent);
        return Task.FromResult(agent);
    }

    public Task<AgentDefinition> UpsertAsync(AgentCreateRequest request, CancellationToken ct)
    {
        var definition = new AgentDefinition
        {
            Id = request.Id.Trim(),
            Name = request.Name.Trim(),
            Description = request.Description?.Trim() ?? string.Empty,
            RuntimeKind = string.IsNullOrWhiteSpace(request.RuntimeKind) ? AgentRuntimeKinds.Azure : request.RuntimeKind.Trim(),
            SystemInstructions = request.SystemInstructions?.Trim() ?? string.Empty,
            Temperature = request.Temperature is >= 0 and <= 2 ? request.Temperature.Value : 0.3,
            Tools = (request.Tools ?? Array.Empty<string>()).Select(static t => t.Trim()).Where(static t => !string.IsNullOrWhiteSpace(t)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray(),
            Workflows = (request.Workflows ?? Array.Empty<string>()).Select(static w => w.Trim()).Where(static w => !string.IsNullOrWhiteSpace(w)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray(),
            Files = (request.Files ?? Array.Empty<string>()).Select(static f => f.Trim()).Where(static f => !string.IsNullOrWhiteSpace(f)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray(),
        };

        _agents.AddOrUpdate(definition.Id, definition, (_, _) => definition);
        _logger.LogInformation("Agent {AgentId} upserted with runtime {Runtime}", definition.Id, definition.RuntimeKind);
        return Task.FromResult(definition);
    }

    public async Task UpdateAssignmentsAsync(string agentId, IReadOnlyList<string> toolIds, CancellationToken ct)
    {
        if (!_agents.TryGetValue(agentId, out var existing))
        {
            throw new InvalidOperationException($"Agent {agentId} is not registered.");
        }

        var updated = existing with
        {
            Tools = toolIds.Select(static t => t.Trim()).Where(static t => !string.IsNullOrWhiteSpace(t)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray()
        };

        _agents[agentId] = updated;
        _logger.LogInformation("Agent {AgentId} assignments updated", agentId);
        await Task.CompletedTask;
    }

    public void Seed(IEnumerable<AgentDefinition> agents)
    {
        foreach (var agent in agents)
        {
            _agents.TryAdd(agent.Id, agent);
        }
    }
}
