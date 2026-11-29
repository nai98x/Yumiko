using Yumiko.Model.Entities;

namespace Yumiko.Application.Forecast;

public static class UpcomingForecast
{
    /// <summary>The next <paramref name="count"/> 3-hour steps that have not started yet.</summary>
    public static IReadOnlyList<ForecastEntry> Next(WeatherForecast forecast, long nowUnixSeconds, int count) =>
        forecast.Entries
            .Where(entry => entry.Timestamp >= nowUnixSeconds)
            .OrderBy(entry => entry.Timestamp)
            .Take(count)
            .ToList();
}
