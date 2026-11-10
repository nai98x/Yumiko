using DSharpPlus;
using DSharpPlus.EventArgs;
using Microsoft.Extensions.DependencyInjection;
using Yumiko.Bot.Events.Handlers;
using Yumiko.Bot.Observability;

namespace Yumiko.Bot.Events;

public static class EventHandlerRegistrar
{
    public static IServiceCollection AddDiscordEventHandlers(this IServiceCollection services)
    {
        services.AddSingleton<SessionCreatedHandler>();
        services.AddSingleton<SessionResumedHandler>();
        services.AddSingleton<ZombiedHandler>();
        services.AddSingleton<GuildDownloadCompletedHandler>();
        services.AddSingleton<GuildCreatedHandler>();
        services.AddSingleton<GuildDeletedHandler>();
        services.AddSingleton<ComponentInteractionHandler>();
        return services;
    }

    // Each handler is resolved only when the event fires, via c.ServiceProvider. This breaks
    // the DiscordClient -> Handler -> DiscordBotService -> DiscordClient cycle of the startup and lets
    // the handlers inject their dependencies by constructor.
    public static EventHandlingBuilder BindEventHandlers(this EventHandlingBuilder builder)
    {
        return builder
            .HandleSessionCreated((c, e) => Trace(e, () => c.ServiceProvider.GetRequiredService<SessionCreatedHandler>().Handle(c, e)))
            .HandleSessionResumed((c, e) => Trace(e, () => c.ServiceProvider.GetRequiredService<SessionResumedHandler>().Handle(c, e)))
            .HandleZombied((c, e) => Trace(e, () => c.ServiceProvider.GetRequiredService<ZombiedHandler>().Handle(c, e)))
            .HandleGuildDownloadCompleted((c, e) => Trace(e, () => c.ServiceProvider.GetRequiredService<GuildDownloadCompletedHandler>().Handle(c, e)))
            .HandleGuildCreated((c, e) => Trace(e, () => c.ServiceProvider.GetRequiredService<GuildCreatedHandler>().Handle(c, e)))
            .HandleGuildDeleted((c, e) => Trace(e, () => c.ServiceProvider.GetRequiredService<GuildDeletedHandler>().Handle(c, e)))
            .HandleComponentInteractionCreated((c, e) => Trace(e, () => c.ServiceProvider.GetRequiredService<ComponentInteractionHandler>().Handle(c, e)));
    }

    private static Task Trace<TArgs>(TArgs _, Func<Task> handle) where TArgs : DiscordEventArgs =>
        Telemetry.TraceEventAsync(EventName<TArgs>.Value, handle);

    private static class EventName<TArgs>
    {
        public static readonly string Value = typeof(TArgs).Name.Replace("EventArgs", "");
    }
}
