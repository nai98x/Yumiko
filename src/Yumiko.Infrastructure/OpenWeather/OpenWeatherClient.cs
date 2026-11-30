using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using System.Web;
using Yumiko.Model.Entities;
using Yumiko.Model.Interfaces;

namespace Yumiko.Infrastructure.OpenWeather;

internal sealed class OpenWeatherClient(HttpClient http, string apiKey) : IWeatherClient
{
    public async Task<Weather?> GetWeatherAsync(string city, string country, string language, CancellationToken cancellationToken = default)
    {
        WeatherResponse? data = await GetAsync<WeatherResponse>("weather", city, country, language, cancellationToken);
        if (data is null)
        {
            return null;
        }

        WeatherCondition? condition = data.Weather?.FirstOrDefault();

        return new Weather
        {
            CityId = data.Id,
            CityName = data.Name ?? city,
            CountryCode = data.Sys?.Country,
            Description = condition?.Description,
            Icon = condition?.Icon,
            Temperature = data.Main?.Temp ?? 0,
            TemperatureMin = data.Main?.TempMin ?? 0,
            TemperatureMax = data.Main?.TempMax ?? 0,
            FeelsLike = data.Main?.FeelsLike ?? 0,
            Humidity = data.Main?.Humidity ?? 0,
            WindSpeedKmh = (data.Wind?.Speed ?? 0) * 3.6m,
            WindDegrees = data.Wind?.Deg,
            Sunrise = data.Sys?.Sunrise ?? 0,
            Sunset = data.Sys?.Sunset ?? 0,
            TimezoneOffset = data.Timezone,
        };
    }

    public async Task<WeatherForecast?> GetForecastAsync(string city, string country, string language, CancellationToken cancellationToken = default)
    {
        ForecastResponse? data = await GetAsync<ForecastResponse>("forecast", city, country, language, cancellationToken);
        if (data is null)
        {
            return null;
        }

        return new WeatherForecast
        {
            TimezoneOffset = data.City?.Timezone ?? 0,
            Entries = (data.List ?? []).Select(item =>
            {
                WeatherCondition? condition = item.Weather?.FirstOrDefault();
                return new ForecastEntry
                {
                    Timestamp = item.Dt,
                    Temperature = item.Main?.Temp ?? 0,
                    TemperatureMin = item.Main?.TempMin ?? 0,
                    TemperatureMax = item.Main?.TempMax ?? 0,
                    Icon = condition?.Icon,
                    Description = condition?.Description,
                    PrecipitationProbability = item.Pop,
                };
            }).ToList(),
        };
    }

    private async Task<T?> GetAsync<T>(string endpoint, string city, string country, string language, CancellationToken cancellationToken)
        where T : class
    {
        string url = $"{endpoint}?q={HttpUtility.UrlEncode(city)},{country}&appid={apiKey}&lang={language}&units=metric";

        using HttpResponseMessage response = await http.GetAsync(url, cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<T>(cancellationToken);
    }
}

internal sealed class WeatherResponse
{
    [JsonPropertyName("id")]
    public long Id { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("weather")]
    public List<WeatherCondition>? Weather { get; set; }

    [JsonPropertyName("main")]
    public WeatherMain? Main { get; set; }

    [JsonPropertyName("wind")]
    public WeatherWind? Wind { get; set; }

    [JsonPropertyName("sys")]
    public WeatherSys? Sys { get; set; }

    [JsonPropertyName("timezone")]
    public int Timezone { get; set; }
}

internal sealed class WeatherCondition
{
    [JsonPropertyName("description")]
    public string? Description { get; set; }

    [JsonPropertyName("icon")]
    public string? Icon { get; set; }
}

internal sealed class WeatherMain
{
    [JsonPropertyName("temp")]
    public decimal Temp { get; set; }

    [JsonPropertyName("feels_like")]
    public decimal FeelsLike { get; set; }

    [JsonPropertyName("temp_min")]
    public decimal TempMin { get; set; }

    [JsonPropertyName("temp_max")]
    public decimal TempMax { get; set; }

    [JsonPropertyName("humidity")]
    public int Humidity { get; set; }
}

internal sealed class WeatherWind
{
    /// <summary>In m/s: OpenWeatherMap has no km/h unit.</summary>
    [JsonPropertyName("speed")]
    public decimal Speed { get; set; }

    [JsonPropertyName("deg")]
    public int? Deg { get; set; }
}

internal sealed class WeatherSys
{
    [JsonPropertyName("country")]
    public string? Country { get; set; }

    [JsonPropertyName("sunrise")]
    public long Sunrise { get; set; }

    [JsonPropertyName("sunset")]
    public long Sunset { get; set; }
}

internal sealed class ForecastResponse
{
    [JsonPropertyName("list")]
    public List<ForecastItem>? List { get; set; }

    [JsonPropertyName("city")]
    public ForecastCity? City { get; set; }
}

internal sealed class ForecastItem
{
    [JsonPropertyName("dt")]
    public long Dt { get; set; }

    [JsonPropertyName("main")]
    public WeatherMain? Main { get; set; }

    [JsonPropertyName("weather")]
    public List<WeatherCondition>? Weather { get; set; }

    [JsonPropertyName("pop")]
    public decimal Pop { get; set; }
}

internal sealed class ForecastCity
{
    [JsonPropertyName("timezone")]
    public int Timezone { get; set; }
}
