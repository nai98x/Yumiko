using Yumiko.Application.Forecast;

namespace Yumiko.Application.Tests.Forecast;

public class WeatherEmojiTests
{
    [Theory]
    [InlineData("01d", "☀️")]
    [InlineData("01n", "🌙")]
    [InlineData("02d", "🌤️")]
    [InlineData("04n", "☁️")]
    [InlineData("10d", "🌦️")]
    [InlineData("10n", "🌧️")]
    [InlineData("11d", "⛈️")]
    [InlineData("13d", "🌨️")]
    [InlineData("50n", "🌫️")]
    public void FromIcon_MapsKnownCodes(string icon, string expected) =>
        Assert.Equal(expected, WeatherEmoji.FromIcon(icon));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("99d")]
    [InlineData("01")]
    public void FromIcon_FallsBackOnUnknownCodes(string? icon) =>
        Assert.Equal("🌡️", WeatherEmoji.FromIcon(icon));
}
