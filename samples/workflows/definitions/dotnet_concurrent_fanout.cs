// Concurrent fan-out workflow illustrating parallel tool execution
using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

var loggerFactory = LoggerFactory.Create(builder => builder.AddSimpleConsole());
var logger = loggerFactory.CreateLogger("concurrent-demo");

var tasks = new[]
{
    new WorkflowTask("search", "Find latest market news"),
    new WorkflowTask("analytics", "Run portfolio risk analysis"),
    new WorkflowTask("summary", "Draft client-ready summary")
};

var outputs = new ConcurrentBag<string>();
await Parallel.ForEachAsync(tasks, async (task, ct) =>
{
    logger.LogInformation("Dispatching {TaskId}", task.Id);
    await Task.Delay(Random.Shared.Next(80, 200), ct);
    outputs.Add($"{task.Id}: completed {task.Instruction}");
});

foreach (var line in outputs)
{
    Console.WriteLine(line);
}

public sealed record WorkflowTask(string Id, string Instruction);
