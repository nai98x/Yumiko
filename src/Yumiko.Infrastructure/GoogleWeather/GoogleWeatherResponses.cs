using System.Text.Json.Serialization;

namespace Yumiko.Infrastructure.GoogleWeather;

internal sealed class GeocodeResponse
{
    [JsonPropertyName("status")]
    public string? Status { get; set; }

    [JsonPropertyName("error_message")]
    public string? ErrorMessage { get; set; }

    [JsonPropertyName("results")]
    public List<GeocodeResult>? Results { get; set; }
}

internal sealed class GeocodeResult
{
    [JsonPropertyName("address_components")]
    public List<AddressComponent>? AddressComponents { get; set; }

    [JsonPropertyName("geometry")]
    public GeocodeGeometry? Geometry { get; set; }

    [JsonPropertyName("partial_match")]
    public bool PartialMatch { get; set; }

    [JsonPropertyName("types")]
    public List<string>? Types { get; set; }
}

internal sealed class AddressComponent
{
    [JsonPropertyName("long_name")]
    public string? LongName { get; set; }

    [JsonPropertyName("short_name")]
    public string? ShortName { get; set; }

    [JsonPropertyName("types")]
    public List<string>? Types { get; set; }

    public bool Is(string type) => Types?.Contains(type) == true;
}

internal sealed class GeocodeGeometry
{
    [JsonPropertyName("location")]
    public GeocodeLocation? Location { get; set; }
}

internal sealed class GeocodeLocation
{
    [JsonPropertyName("lat")]
    public decimal Lat { get; set; }

    [JsonPropertyName("lng")]
    public decimal Lng { get; set; }
}

internal sealed class CurrentConditionsResponse
{
    [JsonPropertyName("isDaytime")]
    public bool IsDaytime { get; set; }

    [JsonPropertyName("weatherCondition")]
    public GoogleCondition? WeatherCondition { get; set; }

    [JsonPropertyName("temperature")]
    public GoogleTemperature? Temperature { get; set; }

    [JsonPropertyName("feelsLikeTemperature")]
    public GoogleTemperature? FeelsLikeTemperature { get; set; }

    [JsonPropertyName("relativeHumidity")]
    public int RelativeHumidity { get; set; }

    [JsonPropertyName("wind")]
    public GoogleWind? Wind { get; set; }
}

internal sealed class ForecastHoursResponse
{
    [JsonPropertyName("forecastHours")]
    public List<ForecastHour>? ForecastHours { get; set; }
}

internal sealed class ForecastHour
{
    [JsonPropertyName("interval")]
    public GoogleInterval? Interval { get; set; }

    [JsonPropertyName("displayDateTime")]
    public GoogleDateTime? DisplayDateTime { get; set; }

    [JsonPropertyName("isDaytime")]
    public bool IsDaytime { get; set; }

    [JsonPropertyName("weatherCondition")]
    public GoogleCondition? WeatherCondition { get; set; }

    [JsonPropertyName("temperature")]
    public GoogleTemperature? Temperature { get; set; }

    [JsonPropertyName("precipitation")]
    public GooglePrecipitation? Precipitation { get; set; }
}

internal sealed class ForecastDaysResponse
{
    [JsonPropertyName("forecastDays")]
    public List<ForecastDay>? ForecastDays { get; set; }
}

internal sealed class ForecastDay
{
    [JsonPropertyName("displayDate")]
    public GoogleDate? DisplayDate { get; set; }

    [JsonPropertyName("daytimeForecast")]
    public ForecastDayPart? DaytimeForecast { get; set; }

    [JsonPropertyName("nighttimeForecast")]
    public ForecastDayPart? NighttimeForecast { get; set; }

    [JsonPropertyName("fullDayForecast")]
    public ForecastDayPart? FullDayForecast { get; set; }

    [JsonPropertyName("maxTemperature")]
    public GoogleTemperature? MaxTemperature { get; set; }

    [JsonPropertyName("minTemperature")]
    public GoogleTemperature? MinTemperature { get; set; }

    [JsonPropertyName("sunEvents")]
    public GoogleSunEvents? SunEvents { get; set; }

    [JsonIgnore]
    public DateOnly Date => DisplayDate is { } date ? new DateOnly(date.Year, date.Month, date.Day) : DateOnly.MinValue;
}

internal sealed class ForecastDayPart
{
    [JsonPropertyName("weatherCondition")]
    public GoogleCondition? WeatherCondition { get; set; }

    [JsonPropertyName("precipitation")]
    public GooglePrecipitation? Precipitation { get; set; }
}

internal sealed class GoogleCondition
{
    [JsonPropertyName("iconBaseUri")]
    public string? IconBaseUri { get; set; }

    [JsonPropertyName("description")]
    public GoogleText? Description { get; set; }

    [JsonPropertyName("type")]
    public string? Type { get; set; }
}

internal sealed class GoogleText
{
    [JsonPropertyName("text")]
    public string? Text { get; set; }
}

internal sealed class GoogleTemperature
{
    [JsonPropertyName("degrees")]
    public decimal Degrees { get; set; }
}

internal sealed class GoogleWind
{
    [JsonPropertyName("direction")]
    public GoogleWindDirection? Direction { get; set; }

    [JsonPropertyName("speed")]
    public GoogleWindSpeed? Speed { get; set; }
}

internal sealed class GoogleWindDirection
{
    /// <summary>Where the wind blows from.</summary>
    [JsonPropertyName("degrees")]
    public int Degrees { get; set; }
}

internal sealed class GoogleWindSpeed
{
    [JsonPropertyName("value")]
    public decimal Value { get; set; }
}

internal sealed class GooglePrecipitation
{
    [JsonPropertyName("probability")]
    public GoogleProbability? Probability { get; set; }
}

internal sealed class GoogleProbability
{
    [JsonPropertyName("percent")]
    public int Percent { get; set; }
}

internal sealed class GoogleInterval
{
    [JsonPropertyName("startTime")]
    public DateTimeOffset StartTime { get; set; }
}

internal sealed class GoogleDate
{
    [JsonPropertyName("year")]
    public int Year { get; set; }

    [JsonPropertyName("month")]
    public int Month { get; set; }

    [JsonPropertyName("day")]
    public int Day { get; set; }
}

internal sealed class GoogleDateTime
{
    [JsonPropertyName("utcOffset")]
    public string? UtcOffset { get; set; }
}

internal sealed class GoogleSunEvents
{
    [JsonPropertyName("sunriseTime")]
    public DateTimeOffset? SunriseTime { get; set; }

    [JsonPropertyName("sunsetTime")]
    public DateTimeOffset? SunsetTime { get; set; }
}
