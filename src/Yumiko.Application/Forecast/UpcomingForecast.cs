using Yumiko.Model.Entities;

namespace Yumiko.Application.Forecast;

public static class UpcomingForecast
{
    /// <summary>
    /// The next <paramref name="count"/> steps that have not started yet, at least
    /// <paramref name="stepHours"/> hours apart from each other.
    /// </summary>
    public static IReadOnlyList<ForecastEntry> Next(WeatherForecast forecast, long nowUnixSeconds, int count, int stepHours)
    {
        List<ForecastEntry> steps = [];

        foreach (ForecastEntry entry in forecast.Entries.Where(entry => entry.Timestamp >= nowUnixSeconds).OrderBy(entry => entry.Timestamp))
        {
            if (steps.Count == count)
            {
                break;
            }

            if (steps.Count == 0 || entry.Timestamp >= steps[^1].Timestamp + stepHours * 3600L)
            {
                steps.Add(entry);
            }
        }

        return steps;
    }
}
