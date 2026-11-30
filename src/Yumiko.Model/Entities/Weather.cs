namespace Yumiko.Model.Entities;

public class Weather
{
    public required long CityId { get; init; }

    public required string CityName { get; init; }

    /// <summary>ISO 3166-1 alpha-2 code, e.g. <c>UY</c>.</summary>
    public string? CountryCode { get; init; }

    public string? Description { get; init; }

    /// <summary>OpenWeatherMap icon code, e.g. <c>10d</c>.</summary>
    public string? Icon { get; init; }

    public decimal Temperature { get; init; }

    public decimal TemperatureMin { get; init; }

    public decimal TemperatureMax { get; init; }

    public decimal FeelsLike { get; init; }

    public int Humidity { get; init; }

    public decimal WindSpeedKmh { get; init; }

    /// <summary>Where the wind blows from, in degrees clockwise from north.</summary>
    public int? WindDegrees { get; init; }

    public long Sunrise { get; init; }

    public long Sunset { get; init; }

    /// <summary>Shift of the location from UTC, in seconds.</summary>
    public int TimezoneOffset { get; init; }
}
