namespace Yumiko.Application.Forecast;

public static class WeatherEmoji
{
    private const string Fallback = "🌡️";

    /// <param name="icon">OpenWeatherMap icon code: two digits for the condition plus <c>d</c> (day) or <c>n</c> (night).</param>
    public static string FromIcon(string? icon)
    {
        if (icon is not { Length: 3 })
        {
            return Fallback;
        }

        bool night = icon[2] == 'n';

        return icon[..2] switch
        {
            "01" => night ? "🌙" : "☀️",
            "02" => night ? "☁️" : "🌤️",
            "03" => night ? "☁️" : "⛅",
            "04" => "☁️",
            "09" => "🌧️",
            "10" => night ? "🌧️" : "🌦️",
            "11" => "⛈️",
            "13" => "🌨️",
            "50" => "🌫️",
            _ => Fallback,
        };
    }
}
