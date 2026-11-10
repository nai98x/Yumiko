using System.Diagnostics;
using System.Diagnostics.Metrics;
using Serilog.Context;

namespace Yumiko.Bot.Observability;

public enum GuildChange
{
    Joined,
    Left
}

public enum TriviaRoundOutcome
{
    Guessed,
    NotGuessed
}

// Root spans of what the bot triggers (commands, Discord events, scheduled tasks): the HTTP calls and
// queries made inside become children of the same trace, and the logs written inside carry the
// command/event/task as a property so they can be filtered in Loki.
// Metrics only carry bounded-cardinality labels (command/event/task names and outcome): every
// combination is a series and the Grafana Cloud plan limits the active series.
public static class Telemetry
{
    public const string SourceName = "Yumiko";

    public const string OutcomeOk = "ok";
    public const string OutcomeError = "error";
    public const string OutcomeChecksFailed = "checks_failed";

    public static readonly ActivitySource Source = new(SourceName);

    private static readonly Meter Meter = new(SourceName);

    private static readonly InstrumentAdvice<double> DurationBuckets = new()
    {
        HistogramBucketBoundaries = [0.05, 0.1, 0.25, 0.5, 1, 2.5, 5, 10]
    };

    public static readonly Histogram<double> CommandDuration = Meter.CreateHistogram(
        "bot.command.duration", "s", "Command execution duration", advice: DurationBuckets);

    private static readonly Histogram<double> EventDuration = Meter.CreateHistogram(
        "bot.event.duration", "s", "Discord event handling duration", advice: DurationBuckets);

    private static readonly Histogram<double> TaskDuration = Meter.CreateHistogram(
        "bot.task.duration", "s", "Scheduled task duration", advice: DurationBuckets);

    private static readonly Counter<long> GuildChanges = Meter.CreateCounter<long>(
        "bot.guild.changes", "{change}", "Guilds the bot joined or left");

    private static readonly Counter<long> TriviaRounds = Meter.CreateCounter<long>(
        "bot.trivia.rounds", "{round}", "Trivia rounds played, by outcome");

    public static void RecordGuildChange(GuildChange change) =>
        GuildChanges.Add(1, new KeyValuePair<string, object?>("change", change == GuildChange.Joined ? "joined" : "left"));

    public static void RecordTriviaRound(TriviaRoundOutcome outcome) =>
        TriviaRounds.Add(1, new KeyValuePair<string, object?>("outcome", outcome == TriviaRoundOutcome.Guessed ? "guessed" : "not_guessed"));

    public static Task TraceEventAsync(string eventName, Func<Task> work) =>
        TraceAsync($"event {eventName}", EventDuration, new KeyValuePair<string, object?>("event", eventName), work);

    public static Task TraceTaskAsync(string task, Func<Task> work) =>
        TraceAsync($"task {task}", TaskDuration, new KeyValuePair<string, object?>("task", task), work);

    public static ObservableGauge<double> CreateGatewayLatency(Func<IEnumerable<(int Shard, TimeSpan Ping)>> measure) =>
        Meter.CreateObservableGauge(
            "bot.gateway.latency",
            () => measure()
                .Where(s => s.Ping.TotalMilliseconds > 0)
                .Select(s => new Measurement<double>(s.Ping.TotalMilliseconds, new KeyValuePair<string, object?>("shard", s.Shard))),
            "ms",
            "Heartbeat latency with the Discord gateway, per shard");

    public static ObservableGauge<int> CreateGuildCount(Func<int> count) =>
        Meter.CreateObservableGauge(
            "bot.guilds",
            () => count() is > 0 and var guilds ? [new Measurement<int>(guilds)] : Array.Empty<Measurement<int>>(),
            "{guild}",
            "Guilds the bot is in");

    public static void RecordWait(Activity? activity, Measurement measurement)
    {
        if (activity is not null && measurement.UserWait > TimeSpan.Zero)
            activity.SetTag("bot.user_wait.duration", measurement.UserWait.TotalSeconds);
    }

    public static void MarkError(Activity? activity, Exception ex)
    {
        if (activity is null)
            return;

        activity.AddException(ex);
        activity.SetStatus(ActivityStatusCode.Error, ex.Message);
    }

    private static async Task TraceAsync(string spanName, Histogram<double> duration, KeyValuePair<string, object?> label, Func<Task> work)
    {
        using Activity? activity = Source.StartActivity(spanName);
        using IDisposable logContext = LogContext.PushProperty(label.Key, label.Value);
        Measurement measurement = Measurement.Start();

        try
        {
            await work();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            measurement.Outcome = OutcomeError;
            MarkError(activity, ex);
            throw;
        }
        finally
        {
            RecordWait(activity, measurement);
            duration.Record(measurement.ActiveTime.TotalSeconds, label, new KeyValuePair<string, object?>("outcome", measurement.Outcome));
        }
    }
}
