using Yumiko.Application.Forecast;
using Yumiko.Model.Entities;

namespace Yumiko.Application.Tests.Forecast;

public class UpcomingForecastTests
{
    private const int ThreeHours = 3 * 3600;
    private const long Start = 1_796_000_000;

    private static WeatherForecast Steps(params long[] timestamps) =>
        new() { Entries = timestamps.Select(t => new ForecastEntry { Timestamp = t }).ToList() };

    [Fact]
    public void Next_SkipsStepsAlreadyStarted()
    {
        WeatherForecast forecast = Steps(Start, Start + ThreeHours, Start + 2 * ThreeHours);

        IReadOnlyList<ForecastEntry> next = UpcomingForecast.Next(forecast, Start + 60, count: 5, stepHours: 3);

        Assert.Equal([Start + ThreeHours, Start + 2 * ThreeHours], next.Select(e => e.Timestamp));
    }

    [Fact]
    public void Next_TakesAtMostCountInOrder()
    {
        WeatherForecast forecast = Steps(Start + 2 * ThreeHours, Start, Start + 3 * ThreeHours, Start + ThreeHours);

        IReadOnlyList<ForecastEntry> next = UpcomingForecast.Next(forecast, Start, count: 3, stepHours: 3);

        Assert.Equal([Start, Start + ThreeHours, Start + 2 * ThreeHours], next.Select(e => e.Timestamp));
    }

    [Fact]
    public void Next_ReturnsNothingWhenTheForecastIsOver() =>
        Assert.Empty(UpcomingForecast.Next(Steps(Start), Start + 1, count: 5, stepHours: 3));

    [Fact]
    public void Next_SpacesOutHourlySteps()
    {
        WeatherForecast forecast = Steps([.. Enumerable.Range(0, 24).Select(i => Start + i * 3600L)]);

        IReadOnlyList<ForecastEntry> next = UpcomingForecast.Next(forecast, Start + 60, count: 3, stepHours: 3);

        Assert.Equal([Start + 3600, Start + 3600 + ThreeHours, Start + 3600 + 2 * ThreeHours], next.Select(e => e.Timestamp));
    }
}
