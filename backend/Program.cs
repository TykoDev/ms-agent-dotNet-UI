using Microsoft.AspNetCore.SignalR;
using Azure;
using Azure.AI.Inference;
using Azure.AI.OpenAI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Backend;
using Backend.Models;
using Backend.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// OpenAPI for quick testing
builder.Services.AddOpenApi();

// Add controllers and SignalR
builder.Services.AddControllers();
builder.Services.AddSignalR();
builder.Services.AddHttpClient();

builder.Services.AddSingleton<IAgentRegistry, AgentRegistry>();
builder.Services.AddSingleton<IAgentService, AgentExecutionService>();
builder.Services.AddSingleton<IEnvironmentSnapshot, EnvironmentSnapshotService>();
builder.Services.AddSingleton<IToolStateService, ToolStateService>();
// Tooling and workflows
builder.Services.AddSingleton<Backend.Services.ToolExecution.IToolRouter, Backend.Services.ToolExecution.ToolRouter>();
builder.Services.AddSingleton<Backend.Services.ToolExecution.BraveWebSearchProvider>();
builder.Services.AddSingleton<Backend.Services.ToolExecution.BingWebSearchProvider>();
builder.Services.AddSingleton<Backend.Services.ToolExecution.IKnowledgeBaseProvider, Backend.Services.ToolExecution.AzureAISearchProvider>();
builder.Services.AddSingleton<Backend.Services.ToolExecution.IToolExecutor, Backend.Services.ToolExecution.SearchToolExecutor>();
builder.Services.AddSingleton<Backend.Services.ToolExecution.IToolExecutor, Backend.Services.ToolExecution.KnowledgeBaseToolExecutor>();
builder.Services.AddSingleton<Backend.Services.ToolExecution.IWorkflowRunner, Backend.Services.ToolExecution.SimpleWorkflowRunner>();
builder.Services.AddSingleton<Backend.Services.ToolExecution.IToolExecutor, Backend.Services.ToolExecution.RunWorkflowToolExecutor>();
builder.Services.AddSingleton<Backend.Services.ToolExecution.IToolExecutor, Backend.Services.ToolExecution.FormatResultsToolExecutor>();

// Now that executors are registered, create the config service which discovers them
builder.Services.AddSingleton<Backend.Services.IExecutorConfigService, Backend.Services.ExecutorConfigService>();

// Finally, compose the configurable web search provider (used by SearchToolExecutor through IWebSearchProvider)
builder.Services.AddSingleton<Backend.Services.ToolExecution.IWebSearchProvider, Backend.Services.ToolExecution.ConfigurableWebSearchProvider>(sp =>
{
    var bing = sp.GetRequiredService<Backend.Services.ToolExecution.BingWebSearchProvider>();
    var brave = sp.GetRequiredService<Backend.Services.ToolExecution.BraveWebSearchProvider>();
    var execCfg = sp.GetRequiredService<Backend.Services.IExecutorConfigService>();
    var logger = sp.GetRequiredService<ILogger<Backend.Services.ToolExecution.ConfigurableWebSearchProvider>>();
    return new Backend.Services.ToolExecution.ConfigurableWebSearchProvider(bing, brave, execCfg, logger);
});

// Configure Azure AI Inference chat client if enabled
var azureEnabled = builder.Configuration.GetValue("AzureAI:Enabled", false);
if (azureEnabled)
{
    var endpoint = builder.Configuration.GetValue<string>("AzureAI:Endpoint");
    var apiKey = builder.Configuration.GetValue<string>("AzureAI:ApiKey");
    var model = builder.Configuration.GetValue<string>("AzureAI:Model");

    if (string.IsNullOrWhiteSpace(endpoint) || string.IsNullOrWhiteSpace(apiKey) || string.IsNullOrWhiteSpace(model))
    {
        throw new InvalidOperationException("AzureAI is enabled but Endpoint/ApiKey/Model are not configured.");
    }

    // A deployment name may differ from the model id; fall back to the model when unset.
    var deployment = builder.Configuration.GetValue<string>("AzureAI:DeploymentName");
    if (string.IsNullOrWhiteSpace(deployment))
    {
        deployment = model;
    }

    builder.Services.AddSingleton<IChatClient>(_ =>
    {
        var baseUri = new Uri(endpoint!, UriKind.Absolute);

        // Classic Azure OpenAI resources (*.openai.azure.com) expose the deployments API,
        // not the Azure AI Inference (/models) API, so use the Azure OpenAI client for them.
        // The SDK builds the /openai/deployments/... path itself, so only the resource root
        // is needed (any /models or /openai/v1 path in the configured endpoint is ignored).
        if (baseUri.Host.EndsWith(".openai.azure.com", StringComparison.OrdinalIgnoreCase))
        {
            var resourceUri = new Uri(baseUri.GetLeftPart(UriPartial.Authority));
            var azureOpenAi = new AzureOpenAIClient(resourceUri, new AzureKeyCredential(apiKey!));
            return azureOpenAi.GetChatClient(deployment!).AsIChatClient();
        }

        // Azure AI Foundry / model-inference endpoints (e.g. *.services.ai.azure.com/models).
        var modelsUri = baseUri.AbsolutePath.TrimEnd('/').EndsWith("models", StringComparison.OrdinalIgnoreCase)
            ? baseUri
            : new Uri(baseUri, baseUri.AbsolutePath.EndsWith("/") ? "models" : baseUri.AbsolutePath + "/models");

        var client = new ChatCompletionsClient(modelsUri, new AzureKeyCredential(apiKey!));
        return client.AsIChatClient(model!);
    });

}

if (azureEnabled)
{
    // Real Microsoft Agent Framework runtime: definitions become ChatClientAgents with function
    // tools over the executor pipeline; conversations map to framework AgentSessions.
    builder.Services.AddSingleton<IAgentRuntime>(sp =>
        new MafAgentRuntime(
            sp.GetRequiredService<IChatClient>(),
            sp.GetRequiredService<Backend.Services.ToolExecution.IToolRouter>(),
            sp.GetRequiredService<IToolStateService>(),
            sp.GetRequiredService<ILoggerFactory>()
        ));
}
else
{
    // Azure AI is not configured. Register a stub runtime so the app still boots and the UI
    // loads out-of-the-box; chat requests return clear setup guidance instead of crashing.
    builder.Services.AddSingleton<IAgentRuntime, StubAgentRuntime>();
}
builder.Services.AddSingleton<IToolCatalog, ToolCatalogService>();
builder.Services.AddSingleton<IWorkflowCatalog, WorkflowCatalogService>();

// Minimal OpenTelemetry: ASP.NET Core + HTTP client tracing
builder.Services.AddOpenTelemetry()
    .ConfigureResource(r => r.AddService(serviceName: "Backend"))
    .WithTracing(t => t
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation()
        .SetSampler(new AlwaysOnSampler())
        // Exporters can be added later, e.g., .AddOtlpExporter() or Azure Monitor
    );

// CORS for Vite dev server and local hosts
const string CorsPolicy = "DevCors";
builder.Services.AddCors(options =>
{
    options.AddPolicy(name: CorsPolicy, policy =>
    {
        policy.WithOrigins(
                "http://localhost:5173",
                "http://127.0.0.1:5173"
            )
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials(); // SignalR websockets need credentials for cookies/auth if used
    });
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseRouting();

// Apply CORS before mapping hubs/endpoints
app.UseCors(CorsPolicy);

app.MapControllers();

// SignalR hub endpoint
app.MapHub<ChatHub>("/chathub");

SeedSampleData(app.Services, app.Logger);

app.Run();

static void SeedSampleData(IServiceProvider services, ILogger logger)
{
    using var scope = services.CreateScope();
    var registry = scope.ServiceProvider.GetRequiredService<IAgentRegistry>();

    if (registry is not AgentRegistry agentRegistry)
    {
        logger.LogWarning("Agent registry seeding skipped because implementation does not support seeding.");
        return;
    }

    // Seed only the requested agent using the correct tool id 'search-brave'
    var jack = new AgentDefinition
    {
        Id = "pirate",
        Name = "Jack Sparrow",
        Description = "Speaks like a pirate and loves treasure hunts and to help others.",
        RuntimeKind = AgentRuntimeKinds.Maf,
        SystemInstructions = "You are Jack Sparrow the pirate and you love treasure hunts and helping others.",
        Temperature = 1,
        Tools = new[] { "search-brave", "run_workflow" },
        Workflows = new[] { "workflow_deepresearch" }
    };

    // Replace existing registry content with only Jack Sparrow if present (in-memory registry on startup)
    agentRegistry.Seed(new[] { jack });
    logger.LogInformation("Seeded 1 sample agent: {Agent}", jack.Name);
}
