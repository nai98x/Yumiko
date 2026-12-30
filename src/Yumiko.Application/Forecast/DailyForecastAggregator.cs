using Yumiko.Model.Entities;

namespace Yumiko.Application.Forecast;

public static class DailyForecastAggregator
{
    public static DateTime LocalTime(long unixSeconds, int timezoneOffset) =>
        DateTimeOffset.FromUnixTimeSeconds(unixSeconds + timezoneOffset).DateTime;

    public static DateOnly LocalDate(long unixSeconds, int timezoneOffset) =>
        DateOnly.FromDateTime(LocalTime(unixSeconds, timezoneOffset));

    /// <summary>
    /// Takes the days of the provider if it reports them. Otherwise it groups the steps by the local day
    /// of the location. The window rarely starts or ends at midnight, so days with fewer than
    /// <paramref name="minEntriesPerDay"/> steps are left out: their min/max would only cover a few hours.
    /// </summary>
    public static IReadOnlyList<DailyForecast> Aggregate(WeatherForecast forecast, int maxDays, int minEntriesPerDay)
    {
        IEnumerable<DailyForecast> days = forecast.Days.Count > 0
            ? forecast.Days
            : forecast.Entries
                .GroupBy(entry => LocalDate(entry.Timestamp, forecast.TimezoneOffset))
                .Where(day => day.Count() >= minEntriesPerDay)
                .Select(day => ToDaily(day.Key, [.. day], forecast.TimezoneOffset));

        return days.OrderBy(day => day.Date).Take(maxDays).ToList();
    }

    private static DailyForecast ToDaily(DateOnly date, List<ForecastEntry> entries, int timezoneOffset)
    {
        // The step closest to midday describes the day best (a night icon would read as the whole day).
        ForecastEntry representative = entries.MinBy(entry => Math.Abs(LocalTime(entry.Timestamp, timezoneOffset).Hour - 12))!;

        return new DailyForecast(
            date,
            entries.Min(entry => entry.TemperatureMin),
            entries.Max(entry => entry.TemperatureMax),
            representative.Condition,
            representative.Description,
            entries.Max(entry => entry.PrecipitationProbability));
    }
}
