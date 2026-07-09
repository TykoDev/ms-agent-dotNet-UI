// Workflow demonstrating checkpoint persistence and resume semantics
using Microsoft.Extensions.Logging;

var loggerFactory = LoggerFactory.Create(builder => builder.AddSimpleConsole());
var logger = loggerFactory.CreateLogger("checkpoint-demo");

var storage = new Dictionary<string, WorkflowCheckpoint>();

await RunAsync("calculate-risk", storage, logger);

static async Task RunAsync(string workflowId, IDictionary<string, WorkflowCheckpoint> storage, ILogger logger)
{
    if (storage.TryGetValue(workflowId, out var checkpoint))
    {
        logger.LogInformation("Resuming workflow {WorkflowId} from step {Step}", workflowId, checkpoint.Step);
    }
    else
    {
        checkpoint = new WorkflowCheckpoint { Step = 0 };
        storage[workflowId] = checkpoint;
        logger.LogInformation("Starting workflow {WorkflowId}", workflowId);
    }

    while (checkpoint.Step < 3)
    {
        checkpoint.Step++;
        logger.LogInformation("Executing step {Step}", checkpoint.Step);
        await Task.Delay(150);
        storage[workflowId] = checkpoint with { LastUpdated = DateTimeOffset.UtcNow };
    }

    logger.LogInformation("Workflow {WorkflowId} completed", workflowId);
}

public sealed record WorkflowCheckpoint
{
    public int Step { get; init; }
    public DateTimeOffset LastUpdated { get; init; } = DateTimeOffset.UtcNow;
}
