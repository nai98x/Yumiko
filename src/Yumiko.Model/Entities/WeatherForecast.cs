namespace Yumiko.Model.Entities;

public class WeatherForecast
{
    /// <summary>Shift of the location from UTC, in seconds.</summary>
    public int TimezoneOffset { get; init; }

    public required IReadOnlyList<ForecastEntry> Entries { get; init; }
}

/// <summary>One 3-hour step of the forecast.</summary>
public class ForecastEntry
{
    public long Timestamp { get; init; }

    public decimal Temperature { get; init; }

    public decimal TemperatureMin { get; init; }

    public decimal TemperatureMax { get; init; }

    public string? Icon { get; init; }

    public string? Description { get; init; }

    /// <summary>Probability of precipitation, from 0 to 1.</summary>
    public decimal PrecipitationProbability { get; init; }
}
