using System.Diagnostics;

namespace Yumiko.Bot.Observability;

// Ongoing measurement of the command/event/task being executed. The duration reported as a metric is
// the active time: what the bot spends waiting for the user to press a button or fill a modal is not
// processing time and is subtracted.
public sealed class Measurement
{
    private static readonly AsyncLocal<Measurement?> CurrentMeasurement = new();

    private readonly long _start = Stopwatch.GetTimestamp();

    private Measurement()
    {
    }

    public static Measurement? Current => CurrentMeasurement.Value;

    public string Outcome { get; set; } = Telemetry.OutcomeOk;

    public TimeSpan UserWait { get; private set; }

    public TimeSpan ActiveTime => Stopwatch.GetElapsedTime(_start) - UserWait;

    public static Measurement Start() => CurrentMeasurement.Value = new Measurement();

    public void AddWait(TimeSpan wait) => UserWait += wait;
}

public static class UserWaitExtensions
{
    public static async Task<T> WaitingForUser<T>(this Task<T> wait)
    {
        long start = Stopwatch.GetTimestamp();

        try
        {
            return await wait;
        }
        finally
        {
            Measurement.Current?.AddWait(Stopwatch.GetElapsedTime(start));
        }
    }

    public static async Task WaitingForUser(this Task wait)
    {
        long start = Stopwatch.GetTimestamp();

        try
        {
            await wait;
        }
        finally
        {
            Measurement.Current?.AddWait(Stopwatch.GetElapsedTime(start));
        }
    }
}
