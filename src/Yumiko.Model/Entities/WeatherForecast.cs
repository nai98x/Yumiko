using Yumiko.Model.Enum;

namespace Yumiko.Model.Entities;

public class WeatherForecast
{
    /// <summary>Shift of the location from UTC, in seconds.</summary>
    public int TimezoneOffset { get; init; }

    public required IReadOnlyList<ForecastEntry> Entries { get; init; }

    /// <summary>Empty when the provider only reports steps; the days are then built from <see cref="Entries"/>.</summary>
    public IReadOnlyList<DailyForecast> Days { get; init; } = [];
}

/// <summary>One step of the forecast: 1 or 3 hours, depending on the provider.</summary>
public class ForecastEntry
{
    public long Timestamp { get; init; }

    public decimal Temperature { get; init; }

    public decimal TemperatureMin { get; init; }

    public decimal TemperatureMax { get; init; }

    public SkyCondition Condition { get; init; }

    public bool IsNight { get; init; }

    public string? Description { get; init; }

    /// <summary>Probability of precipitation, from 0 to 1.</summary>
    public decimal PrecipitationProbability { get; init; }
}
