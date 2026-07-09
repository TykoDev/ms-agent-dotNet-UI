using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NetAgentDevUI.Runtime;

namespace NetAgentDevUI;

public static class AgentDevUIServiceCollectionExtensions
{
    /// <summary>
    /// Registers the Agent Dev UI services. Pair with <c>app.MapAgentDevUI("/dev-ui")</c>.
    /// Agents registered as keyed <c>AIAgent</c> services (the AddAIAgent hosting convention) are
    /// discovered automatically regardless of registration order; use the options callback to add
    /// agents explicitly or tune conversation/session behavior.
    /// </summary>
    public static IServiceCollection AddAgentDevUI(
        this IServiceCollection services,
        Action<AgentDevUIOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        var options = new AgentDevUIOptions();
        configure?.Invoke(options);
        services.AddSingleton(options);

        // Holds the live IServiceCollection so keyed AIAgent registrations can be enumerated after
        // the container is built, independent of AddAIAgent/AddAgentDevUI call order.
        services.AddSingleton(new KeyedAgentRegistrationSnapshot(services));

        // Idempotent when the host already uses SignalR / memory cache.
        services.AddSignalR();
        services.AddMemoryCache();

        services.TryAddSingleton<IDevUIAgentSource, MafAgentSource>();
        services.TryAddSingleton<ConversationRunManager>();

        return services;
    }
}
