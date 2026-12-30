using Yumiko.Application.Forecast;
using Yumiko.Model.Enum;

namespace Yumiko.Application.Tests.Forecast;

public class SkyConditionsTests
{
    [Theory]
    [InlineData("01d", SkyCondition.Clear)]
    [InlineData("02n", SkyCondition.MostlyClear)]
    [InlineData("03d", SkyCondition.PartlyCloudy)]
    [InlineData("04n", SkyCondition.Cloudy)]
    [InlineData("09d", SkyCondition.Rain)]
    [InlineData("10d", SkyCondition.Showers)]
    [InlineData("11d", SkyCondition.Thunderstorm)]
    [InlineData("13d", SkyCondition.Snow)]
    [InlineData("50n", SkyCondition.Fog)]
    [InlineData("99d", SkyCondition.Unknown)]
    [InlineData("01", SkyCondition.Unknown)]
    [InlineData("", SkyCondition.Unknown)]
    [InlineData(null, SkyCondition.Unknown)]
    public void FromOpenWeatherIcon_MapsTheCode(string? icon, SkyCondition expected) =>
        Assert.Equal(expected, SkyConditions.FromOpenWeatherIcon(icon));

    [Theory]
    [InlineData("CLEAR", SkyCondition.Clear)]
    [InlineData("MOSTLY_CLEAR", SkyCondition.MostlyClear)]
    [InlineData("PARTLY_CLOUDY", SkyCondition.PartlyCloudy)]
    [InlineData("MOSTLY_CLOUDY", SkyCondition.Cloudy)]
    [InlineData("CLOUDY", SkyCondition.Cloudy)]
    [InlineData("WINDY", SkyCondition.Wind)]
    [InlineData("WIND_AND_RAIN", SkyCondition.Rain)]
    [InlineData("SCATTERED_SHOWERS", SkyCondition.Showers)]
    [InlineData("RAIN_PERIODICALLY_HEAVY", SkyCondition.Rain)]
    [InlineData("LIGHT_SNOW_SHOWERS", SkyCondition.Snow)]
    [InlineData("RAIN_AND_SNOW", SkyCondition.Snow)]
    [InlineData("HAIL", SkyCondition.Snow)]
    [InlineData("THUNDERSHOWER", SkyCondition.Thunderstorm)]
    [InlineData("LIGHT_THUNDERSTORM_RAIN", SkyCondition.Thunderstorm)]
    [InlineData("FOG", SkyCondition.Fog)]
    [InlineData("TYPE_UNSPECIFIED", SkyCondition.Unknown)]
    [InlineData("SOMETHING_NEW", SkyCondition.Unknown)]
    [InlineData("", SkyCondition.Unknown)]
    [InlineData(null, SkyCondition.Unknown)]
    public void FromGoogleType_MapsTheGeneralTypes(string? type, SkyCondition expected) =>
        Assert.Equal(expected, SkyConditions.FromGoogleType(type));

    [Theory]
    [InlineData("CLEAR_AFTER_FOG_IN_THE_MORNING", SkyCondition.Clear)]
    [InlineData("CLEAR_WITH_RAIN_LATER", SkyCondition.Showers)]
    [InlineData("CLOUDY_WITH_BRIEF_RAIN", SkyCondition.Rain)]
    [InlineData("CLOUDY_BUT_CLEAR_LATER", SkyCondition.Cloudy)]
    [InlineData("RAIN_ACCOMPANIED_BY_LIGHTNING", SkyCondition.Thunderstorm)]
    [InlineData("RAIN_TEMPORARILY_BECOMING_SLEET", SkyCondition.Snow)]
    [InlineData("VERY_HOT", SkyCondition.Clear)]
    public void FromGoogleType_MapsTheTypesOfJapanAndSouthKorea(string type, SkyCondition expected) =>
        Assert.Equal(expected, SkyConditions.FromGoogleType(type));
}
