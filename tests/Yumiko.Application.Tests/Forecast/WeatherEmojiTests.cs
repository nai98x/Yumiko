using Yumiko.Application.Forecast;
using Yumiko.Model.Enum;

namespace Yumiko.Application.Tests.Forecast;

public class WeatherEmojiTests
{
    [Theory]
    [InlineData(SkyCondition.Clear, false, "☀️")]
    [InlineData(SkyCondition.Clear, true, "🌙")]
    [InlineData(SkyCondition.MostlyClear, false, "🌤️")]
    [InlineData(SkyCondition.Cloudy, true, "☁️")]
    [InlineData(SkyCondition.Showers, false, "🌦️")]
    [InlineData(SkyCondition.Showers, true, "🌧️")]
    [InlineData(SkyCondition.Unknown, false, "🌡️")]
    public void From_DependsOnTheConditionAndTheTimeOfDay(SkyCondition condition, bool isNight, string expected) =>
        Assert.Equal(expected, WeatherEmoji.From(condition, isNight));

    [Fact]
    public void From_CoversEveryKnownCondition() =>
        Assert.All(
            Enum.GetValues<SkyCondition>().Where(condition => condition != SkyCondition.Unknown),
            condition => Assert.NotEqual(WeatherEmoji.From(SkyCondition.Unknown), WeatherEmoji.From(condition)));
}
