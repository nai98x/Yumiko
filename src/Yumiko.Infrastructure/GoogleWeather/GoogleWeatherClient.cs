using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Web;
using Microsoft.Extensions.Logging;
using Yumiko.Application.Forecast;
using Yumiko.Application.Helpers;
using Yumiko.Infrastructure.OpenWeather;
using Yumiko.Model.Entities;
using Yumiko.Model.Enum;
using Yumiko.Model.Interfaces;

namespace Yumiko.Infrastructure.GoogleWeather;

internal sealed class GoogleWeatherClient(
    HttpClient http,
    string apiKey,
    DailyQuota quota,
    OpenWeatherClient fallback,
    ILogger<GoogleWeatherClient> logger) : IWeatherClient
{
    private const string GeocodeUrl = "https://maps.googleapis.com/maps/api/geocode/json";
    private const string WeatherUrl = "https://weather.googleapis.com/v1/";

    // Without coverage, except Indonesia, whose data Google only licenses for internal usage.
    // https://developers.google.com/maps/documentation/weather/coverage
    private static readonly HashSet<string> UnavailableCountries =
        new(StringComparer.OrdinalIgnoreCase) { "CN", "CU", "ID", "IR", "KP", "SY", "VN" };

    public async Task<WeatherReport?> GetWeatherAsync(string city, string country, string language, CancellationToken cancellationToken = default)
    {
        if (UnavailableCountries.Contains(country))
        {
            return await fallback.GetWeatherAsync(city, country, language, cancellationToken);
        }

        if (!quota.TryTake(DateTimeOffset.UtcNow))
        {
            logger.LogWarning("Daily limit of Google weather lookups reached, using OpenWeather");
            return await fallback.GetWeatherAsync(city, country, language, cancellationToken);
        }

        WeatherReport? report;
        string? fallbackCountry;

        try
        {
            (report, fallbackCountry) = await GetFromGoogleAsync(city, country, language, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning(ex, "Google weather failed, using OpenWeather");
            fallbackCountry = country;
            report = null;
        }

        return fallbackCountry is null
            ? report
            : await fallback.GetWeatherAsync(city, fallbackCountry, language, cancellationToken);
    }

    /// <returns>
    /// The report (<c>null</c> if the location does not exist), or the country to ask the fallback for if
    /// Google has no data of the location.
    /// </returns>
    private async Task<(WeatherReport? Report, string? FallbackCountry)> GetFromGoogleAsync(string city, string country, string language, CancellationToken cancellationToken)
    {
        GeocodeResult? place = await GeocodeAsync(city, country, language, cancellationToken);
        if (place?.Geometry?.Location is not { } location)
        {
            return (null, null);
        }

        AddressComponent? countryComponent = place.AddressComponents?.FirstOrDefault(component => component.Is("country"));
        string? countryCode = countryComponent?.ShortName;

        string coordinates = string.Create(CultureInfo.InvariantCulture, $"location.latitude={location.Lat}&location.longitude={location.Lng}");
        string query = $"{coordinates}&languageCode={language}&unitsSystem=METRIC";

        Task<CurrentConditionsResponse?> currentTask = GetWeatherDataAsync<CurrentConditionsResponse>($"currentConditions:lookup?{query}", cancellationToken);
        Task<ForecastHoursResponse?> hoursTask = GetWeatherDataAsync<ForecastHoursResponse>($"forecast/hours:lookup?{query}&hours=24&pageSize=24", cancellationToken);
        Task<ForecastDaysResponse?> daysTask = GetWeatherDataAsync<ForecastDaysResponse>($"forecast/days:lookup?{query}&days=10&pageSize=10", cancellationToken);
        await Task.WhenAll(currentTask, hoursTask, daysTask);

        if (await currentTask is not { } current)
        {
            return (null, countryCode ?? country);
        }

        List<ForecastHour> hours = (await hoursTask)?.ForecastHours ?? [];
        int timezoneOffset = ParseOffset(hours.FirstOrDefault()?.DisplayDateTime?.UtcOffset);

        // Google's days go from 7am to 7am, so before 7am the first one can still be yesterday's.
        DateOnly today = DailyForecastAggregator.LocalDate(DateTimeOffset.UtcNow.ToUnixTimeSeconds(), timezoneOffset);
        List<ForecastDay> days = ((await daysTask)?.ForecastDays ?? []).Where(day => day.Date >= today).ToList();
        ForecastDay? firstDay = days.FirstOrDefault();

        string cityName = CityNameOf(place) ?? city;
        decimal temperature = current.Temperature?.Degrees ?? 0;
        GoogleCondition? condition = current.WeatherCondition;

        Weather weather = new()
        {
            Provider = WeatherProvider.Google,
            SourceUrl = SearchUrlOf(cityName, countryComponent?.LongName, language),
            CityName = cityName,
            CountryCode = countryCode,
            Description = condition?.Description?.Text,
            Condition = SkyConditions.FromGoogleType(condition?.Type),
            IsNight = !current.IsDaytime,
            IconUrl = IconUrlOf(condition),
            Temperature = temperature,
            // The day's range is a forecast: the current reading can fall slightly outside of it.
            TemperatureMin = Math.Min(firstDay?.MinTemperature?.Degrees ?? temperature, temperature),
            TemperatureMax = Math.Max(firstDay?.MaxTemperature?.Degrees ?? temperature, temperature),
            FeelsLike = current.FeelsLikeTemperature?.Degrees ?? temperature,
            Humidity = current.RelativeHumidity,
            WindSpeedKmh = current.Wind?.Speed?.Value ?? 0,
            WindDegrees = current.Wind?.Direction?.Degrees,
            Sunrise = firstDay?.SunEvents?.SunriseTime?.ToUnixTimeSeconds(),
            Sunset = firstDay?.SunEvents?.SunsetTime?.ToUnixTimeSeconds(),
            TimezoneOffset = timezoneOffset,
        };

        WeatherForecast forecast = new()
        {
            TimezoneOffset = timezoneOffset,
            Entries = hours.Select(ToEntry).ToList(),
            Days = days.Select(ToDaily).ToList(),
        };

        return (new WeatherReport(weather, forecast), null);
    }

    private async Task<GeocodeResult?> GeocodeAsync(string city, string country, string language, CancellationToken cancellationToken)
    {
        string url = $"{GeocodeUrl}?address={HttpUtility.UrlEncode(city)}&components=country:{country}&language={language}&key={apiKey}";

        using HttpResponseMessage response = await http.GetAsync(url, cancellationToken);
        response.EnsureSuccessStatusCode();

        GeocodeResponse? data = await response.Content.ReadFromJsonAsync<GeocodeResponse>(cancellationToken);

        // Rejected keys and exhausted quotas also come with a 200.
        if (data?.Status is not ("OK" or "ZERO_RESULTS"))
        {
            throw new HttpRequestException($"Geocoding failed with status {data?.Status}: {data?.ErrorMessage}");
        }

        GeocodeResult? place = data.Results?.FirstOrDefault();

        // When only the country filter matches, the result is the country itself.
        return place is { PartialMatch: true } && place.Types?.Contains("country") == true ? null : place;
    }

    private async Task<T?> GetWeatherDataAsync<T>(string endpoint, CancellationToken cancellationToken)
        where T : class
    {
        using HttpRequestMessage request = new(HttpMethod.Get, WeatherUrl + endpoint);
        request.Headers.Add("X-Goog-Api-Key", apiKey);

        using HttpResponseMessage response = await http.SendAsync(request, cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<T>(cancellationToken);
    }

    /// <summary>The components go from the most to the least specific, and may start with a street or a business.</summary>
    private static string? CityNameOf(GeocodeResult place) =>
        place.AddressComponents?.FirstOrDefault(component => component.Is("political") || component.Is("postal_town"))?.LongName;

    /// <summary>Google has no page per location: its search shows the weather card.</summary>
    private static string SearchUrlOf(string cityName, string? countryName, string language)
    {
        string location = countryName is null || countryName == cityName ? cityName : $"{cityName}, {countryName}";
        return $"https://www.google.com/search?q={HttpUtility.UrlEncode($"weather {location}")}&hl={language}";
    }

    private static ForecastEntry ToEntry(ForecastHour hour)
    {
        decimal temperature = hour.Temperature?.Degrees ?? 0;

        return new ForecastEntry
        {
            Timestamp = hour.Interval?.StartTime.ToUnixTimeSeconds() ?? 0,
            Temperature = temperature,
            TemperatureMin = temperature,
            TemperatureMax = temperature,
            Condition = SkyConditions.FromGoogleType(hour.WeatherCondition?.Type),
            IsNight = !hour.IsDaytime,
            Description = hour.WeatherCondition?.Description?.Text,
            PrecipitationProbability = (hour.Precipitation?.Probability?.Percent ?? 0) / 100m,
        };
    }

    private static DailyForecast ToDaily(ForecastDay day)
    {
        // Japan and South Korea report the whole day instead of its two halves.
        ForecastDayPart? main = day.DaytimeForecast ?? day.FullDayForecast ?? day.NighttimeForecast;

        return new DailyForecast(
            day.Date,
            day.MinTemperature?.Degrees ?? 0,
            day.MaxTemperature?.Degrees ?? 0,
            SkyConditions.FromGoogleType(main?.WeatherCondition?.Type),
            main?.WeatherCondition?.Description?.Text,
            Math.Max(PrecipitationOf(main), PrecipitationOf(day.NighttimeForecast)));
    }

    private static decimal PrecipitationOf(ForecastDayPart? part) => (part?.Precipitation?.Probability?.Percent ?? 0) / 100m;

    private static string? IconUrlOf(GoogleCondition? condition) =>
        condition?.IconBaseUri is { Length: > 0 } uri && !uri.EndsWith("/not_available", StringComparison.Ordinal)
            ? $"{uri}_dark.png"
            : null;

    /// <param name="offset">Protobuf duration, e.g. <c>-10800s</c>.</param>
    private static int ParseOffset(string? offset) =>
        int.TryParse(offset?.TrimEnd('s'), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int seconds) ? seconds : 0;
}
