using Yumiko.Model.Enum;

namespace Yumiko.Model.Entities;

public class Weather
{
    public required WeatherProvider Provider { get; init; }

    /// <summary>Page with the weather of the location on the provider's site.</summary>
    public required string SourceUrl { get; init; }

    public required string CityName { get; init; }

    /// <summary>ISO 3166-1 alpha-2 code, e.g. <c>UY</c>.</summary>
    public string? CountryCode { get; init; }

    public string? Description { get; init; }

    public SkyCondition Condition { get; init; }

    public bool IsNight { get; init; }

    public string? IconUrl { get; init; }

    public decimal Temperature { get; init; }

    public decimal TemperatureMin { get; init; }

    public decimal TemperatureMax { get; init; }

    public decimal FeelsLike { get; init; }

    public int Humidity { get; init; }

    public decimal WindSpeedKmh { get; init; }

    /// <summary>Where the wind blows from, in degrees clockwise from north.</summary>
    public int? WindDegrees { get; init; }

    /// <summary><c>null</c> when the sun does not rise that day (polar regions).</summary>
    public long? Sunrise { get; init; }

    /// <summary><c>null</c> when the sun does not set that day (polar regions).</summary>
    public long? Sunset { get; init; }

    /// <summary>Shift of the location from UTC, in seconds.</summary>
    public int TimezoneOffset { get; init; }
}
