using DSharpPlus;
using DSharpPlus.Clients;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using Serilog;
using Yumiko.Bot.Configuration;
using Yumiko.Bot.Observability;

namespace Yumiko.Bot.Extensions;

// Only on the deployed bot (release). The destination (endpoint, protocol, auth headers, service.name
// and resource attributes) comes from the standard OTEL_* environment variables; without
// OTEL_EXPORTER_OTLP_ENDPOINT nothing is exported.
public static class ObservabilityExtensions
{
    private static readonly string[] TraceSources = [Telemetry.SourceName, "System.Net.Http", "Npgsql"];
    private static readonly string[] Meters = [Telemetry.SourceName, "System.Runtime", "System.Net.Http", "System.Net.NameResolution", "Npgsql"];

    public static bool OtlpEnabled { get; } =
        !BotEnvironment.IsDebug
        && !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("OTEL_EXPORTER_OTLP_ENDPOINT"));

    public static LoggerConfiguration WriteToOtlpIfEnabled(this LoggerConfiguration loggerConfiguration) =>
        OtlpEnabled ? loggerConfiguration.WriteTo.OpenTelemetry() : loggerConfiguration;

    public static IServiceCollection AddObservability(this IServiceCollection services)
    {
        if (!OtlpEnabled)
            return services;

        services.AddOpenTelemetry()
            .WithTracing(tracing => tracing
                .AddSource(TraceSources)
                .AddOtlpExporter())
            .WithMetrics(metrics => metrics
                .AddMeter(Meters)
                .AddInstrumentation(sp => Telemetry.CreateGatewayLatency(ShardLatencies(sp.GetRequiredService<IShardOrchestrator>())))
                .AddInstrumentation(sp =>
                {
                    DiscordClient client = sp.GetRequiredService<DiscordClient>();
                    return Telemetry.CreateGuildCount(() => client.Guilds.Count);
                })
                .AddOtlpExporter());

        return services;
    }

    // The orchestrator only knows its shards once connected; until then (or while a shard reconnects)
    // there is nothing to report.
    private static Func<IEnumerable<(int Shard, TimeSpan Ping)>> ShardLatencies(IShardOrchestrator orchestrator) => () =>
    {
        List<(int Shard, TimeSpan Ping)> latencies = [];

        foreach (int shard in orchestrator.GetShardIds())
        {
            try
            {
                if (orchestrator.IsConnected(shard))
                    latencies.Add((shard, orchestrator.GetConnectionLatency(shard)));
            }
            catch (Exception ex) when (ex is KeyNotFoundException or ArgumentOutOfRangeException)
            {
            }
        }

        return latencies;
    };
}
