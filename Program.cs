using System;
using System.Threading.Tasks;
using Microsoft.Agents.AI;

class Program
{
    static async Task Main(string[] args)
    {
        Console.WriteLine("AgentQuickstartCli starting…\n");
        var preCreatedAgents = new[]
        {
            new AgentDefinition("test-agent", "Test Agent")
        };

        foreach (var agentDefinition in preCreatedAgents)
        {
            Console.WriteLine($"Loaded pre-created agent: {agentDefinition.Name} (id: {agentDefinition.Id})");
        }

        var agent = new SimpleEchoAgent();
        var input = args.Length > 0 ? string.Join(' ', args) : "Say hello to the Agent Framework";
        var result = await agent.RunAsync(input);
        Console.WriteLine($"Agent result: {result}");
    }
}

file sealed class SimpleEchoAgent
{
    public Task<string> RunAsync(string input)
    {
        var response = $"Echo: {input}";
        return Task.FromResult(response);
    }
}

file sealed record AgentDefinition(string Id, string Name);
