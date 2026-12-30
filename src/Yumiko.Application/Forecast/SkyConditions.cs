using Yumiko.Model.Enum;

namespace Yumiko.Application.Forecast;

public static class SkyConditions
{
    /// <param name="icon">OpenWeatherMap icon code: two digits for the condition plus <c>d</c> (day) or <c>n</c> (night).</param>
    public static SkyCondition FromOpenWeatherIcon(string? icon) =>
        icon is not { Length: 3 }
            ? SkyCondition.Unknown
            : icon[..2] switch
            {
                "01" => SkyCondition.Clear,
                "02" => SkyCondition.MostlyClear,
                "03" => SkyCondition.PartlyCloudy,
                "04" => SkyCondition.Cloudy,
                "09" => SkyCondition.Rain,
                "10" => SkyCondition.Showers,
                "11" => SkyCondition.Thunderstorm,
                "13" => SkyCondition.Snow,
                "50" => SkyCondition.Fog,
                _ => SkyCondition.Unknown,
            };

    /// <summary>
    /// Google has 40 general types plus about 100 only used in Japan and South Korea, which describe a
    /// whole day (<c>CLEAR_WITH_RAIN_LATER</c>): those take the most severe weather they mention.
    /// </summary>
    public static SkyCondition FromGoogleType(string? type)
    {
        if (string.IsNullOrEmpty(type))
        {
            return SkyCondition.Unknown;
        }

        if (Mentions("THUNDER") || Mentions("LIGHTNING"))
        {
            return SkyCondition.Thunderstorm;
        }

        if (Mentions("SNOW") || Mentions("SLEET") || Mentions("HAIL"))
        {
            return SkyCondition.Snow;
        }

        bool startsClear = type.StartsWith("CLEAR", StringComparison.Ordinal);

        if (Mentions("SHOWER") || (startsClear && Mentions("RAIN")))
        {
            return SkyCondition.Showers;
        }

        if (Mentions("RAIN"))
        {
            return SkyCondition.Rain;
        }

        return type switch
        {
            "FOG" => SkyCondition.Fog,
            "WINDY" => SkyCondition.Wind,
            "MOSTLY_CLEAR" => SkyCondition.MostlyClear,
            "PARTLY_CLOUDY" => SkyCondition.PartlyCloudy,
            "VERY_HOT" => SkyCondition.Clear,
            _ when startsClear => SkyCondition.Clear,
            _ when Mentions("CLOUDY") => SkyCondition.Cloudy,
            _ => SkyCondition.Unknown,
        };

        bool Mentions(string word) => type.Contains(word, StringComparison.Ordinal);
    }
}
