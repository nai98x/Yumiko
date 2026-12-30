using Yumiko.Application.Forecast;
using Yumiko.Model.Entities;
using Yumiko.Model.Enum;

namespace Yumiko.Application.Tests.Forecast;

public class DailyForecastAggregatorTests
{
    private const int ThreeHours = 3 * 3600;

    // 2026-11-30 00:00 UTC
    private static readonly long Midnight = new DateTimeOffset(2026, 11, 30, 0, 0, 0, TimeSpan.Zero).ToUnixTimeSeconds();

    private static ForecastEntry Entry(long timestamp, decimal min = 10, decimal max = 20, SkyCondition condition = SkyCondition.Clear, decimal pop = 0) =>
        new()
        {
            Timestamp = timestamp,
            TemperatureMin = min,
            TemperatureMax = max,
            Condition = condition,
            Description = condition.ToString(),
            PrecipitationProbability = pop,
        };

    private static WeatherForecast Steps(long start, int count, int timezoneOffset = 0) =>
        new()
        {
            TimezoneOffset = timezoneOffset,
            Entries = Enumerable.Range(0, count).Select(i => Entry(start + (long)i * ThreeHours)).ToList(),
        };

    [Fact]
    public void Aggregate_GroupsFullDays()
    {
        IReadOnlyList<DailyForecast> days = DailyForecastAggregator.Aggregate(Steps(Midnight, 16), maxDays: 5, minEntriesPerDay: 4);

        Assert.Equal([new DateOnly(2026, 11, 30), new DateOnly(2026, 12, 1)], days.Select(d => d.Date));
    }

    [Fact]
    public void Aggregate_DropsTruncatedDaysAtBothEnds()
    {
        // Starts at 18:00 (2 steps that day) and covers 8 more full steps plus 3 of the following day.
        WeatherForecast forecast = Steps(Midnight + 6 * ThreeHours, 2 + 8 + 3);

        IReadOnlyList<DailyForecast> days = DailyForecastAggregator.Aggregate(forecast, maxDays: 5, minEntriesPerDay: 4);

        Assert.Equal([new DateOnly(2026, 12, 1)], days.Select(d => d.Date));
    }

    [Fact]
    public void Aggregate_TakesAtMostMaxDays()
    {
        IReadOnlyList<DailyForecast> days = DailyForecastAggregator.Aggregate(Steps(Midnight, 40), maxDays: 3, minEntriesPerDay: 4);

        Assert.Equal(3, days.Count);
        Assert.Equal(new DateOnly(2026, 11, 30), days[0].Date);
    }

    [Fact]
    public void Aggregate_UsesTheLocalDayOfTheLocation()
    {
        // At UTC-3, 00:00 to 02:59 UTC still belong to the previous local day.
        WeatherForecast forecast = Steps(Midnight, 8, timezoneOffset: -3 * 3600);

        IReadOnlyList<DailyForecast> days = DailyForecastAggregator.Aggregate(forecast, maxDays: 5, minEntriesPerDay: 1);

        Assert.Equal(2, days.Count);
        Assert.Equal(new DateOnly(2026, 11, 29), days[0].Date);
        Assert.Equal(new DateOnly(2026, 11, 30), days[1].Date);
    }

    [Fact]
    public void Aggregate_TakesTheExtremesAndTheHighestPrecipitation()
    {
        WeatherForecast forecast = new()
        {
            Entries =
            [
                Entry(Midnight, min: 12, max: 14, pop: 0.1m),
                Entry(Midnight + ThreeHours, min: 8, max: 15, pop: 0.6m),
                Entry(Midnight + 4 * ThreeHours, min: 16, max: 25, pop: 0.3m),
            ],
        };

        DailyForecast day = Assert.Single(DailyForecastAggregator.Aggregate(forecast, maxDays: 5, minEntriesPerDay: 1));

        Assert.Equal(8, day.TemperatureMin);
        Assert.Equal(25, day.TemperatureMax);
        Assert.Equal(0.6m, day.PrecipitationProbability);
    }

    [Fact]
    public void Aggregate_DescribesTheDayWithTheStepClosestToMidday()
    {
        WeatherForecast forecast = new()
        {
            Entries =
            [
                Entry(Midnight, condition: SkyCondition.Clear),
                Entry(Midnight + 3 * ThreeHours, condition: SkyCondition.Rain),
                Entry(Midnight + 4 * ThreeHours, condition: SkyCondition.PartlyCloudy),
                Entry(Midnight + 7 * ThreeHours, condition: SkyCondition.Cloudy),
            ],
        };

        DailyForecast day = Assert.Single(DailyForecastAggregator.Aggregate(forecast, maxDays: 5, minEntriesPerDay: 1));

        Assert.Equal(SkyCondition.PartlyCloudy, day.Condition);
        Assert.Equal(nameof(SkyCondition.PartlyCloudy), day.Description);
    }

    [Fact]
    public void Aggregate_ReturnsNothingForAnEmptyForecast() =>
        Assert.Empty(DailyForecastAggregator.Aggregate(new WeatherForecast { Entries = [] }, maxDays: 5, minEntriesPerDay: 1));

    [Fact]
    public void Aggregate_PrefersTheDaysOfTheProvider()
    {
        DailyForecast first = new(new DateOnly(2026, 11, 30), 5, 15, SkyCondition.Rain, null, 0.5m);
        DailyForecast second = first with { Date = first.Date.AddDays(1) };
        WeatherForecast forecast = new()
        {
            Entries = Steps(Midnight, 16).Entries,
            Days = [second, first, first with { Date = first.Date.AddDays(2) }],
        };

        Assert.Equal([first, second], DailyForecastAggregator.Aggregate(forecast, maxDays: 2, minEntriesPerDay: 4));
    }
}
