// Simplified agent workflow demonstrating the Agents category quickstart
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

var host = Host.CreateDefaultBuilder(args)
    .ConfigureServices((context, services) =>
    {
        services.AddLogging(builder => builder.AddConsole());
        services.AddSingleton<IAgentPlanner, AgentPlanner>();
        services.AddSingleton<IAgentExecutor, AgentExecutor>();
    })
    .Build();

var planner = host.Services.GetRequiredService<IAgentPlanner>();
var executor = host.Services.GetRequiredService<IAgentExecutor>();

var plan = await planner.CreatePlanAsync("Summarise the customer conversation");
await foreach (var step in executor.ExecuteAsync(plan))
{
    Console.WriteLine($"[{step.AgentName}] {step.Output}");
}

public interface IAgentPlanner
{
    Task<IReadOnlyList<AgentStep>> CreatePlanAsync(string objective);
}

public interface IAgentExecutor
{
    IAsyncEnumerable<AgentStep> ExecuteAsync(IReadOnlyList<AgentStep> plan);
}

public sealed record AgentStep(string AgentName, string Instruction, string Output = "");

public sealed class AgentPlanner : IAgentPlanner
{
    public Task<IReadOnlyList<AgentStep>> CreatePlanAsync(string objective)
    {
        var plan = new List<AgentStep>
        {
            new("Analyst", $"Extract key facts from: {objective}"),
            new("Writer", "Compose a concise summary using the facts")
        };
        return Task.FromResult<IReadOnlyList<AgentStep>>(plan);
    }
}

public sealed class AgentExecutor : IAgentExecutor
{
    private readonly ILogger<AgentExecutor> _logger;

    public AgentExecutor(ILogger<AgentExecutor> logger)
    {
        _logger = logger;
    }

    public async IAsyncEnumerable<AgentStep> ExecuteAsync(IReadOnlyList<AgentStep> plan)
    {
        foreach (var step in plan)
        {
            _logger.LogInformation("Executing {Agent} step", step.AgentName);
            await Task.Delay(100);
            yield return step with { Output = $"Completed instruction: {step.Instruction}" };
        }
    }
}
