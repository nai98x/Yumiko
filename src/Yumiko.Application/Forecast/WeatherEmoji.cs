using Yumiko.Model.Enum;

namespace Yumiko.Application.Forecast;

public static class WeatherEmoji
{
    public static string From(SkyCondition condition, bool isNight = false) => condition switch
    {
        SkyCondition.Clear => isNight ? "🌙" : "☀️",
        SkyCondition.MostlyClear => isNight ? "☁️" : "🌤️",
        SkyCondition.PartlyCloudy => isNight ? "☁️" : "⛅",
        SkyCondition.Cloudy => "☁️",
        SkyCondition.Showers => isNight ? "🌧️" : "🌦️",
        SkyCondition.Rain => "🌧️",
        SkyCondition.Thunderstorm => "⛈️",
        SkyCondition.Snow => "🌨️",
        SkyCondition.Fog => "🌫️",
        SkyCondition.Wind => "💨",
        _ => "🌡️",
    };
}
