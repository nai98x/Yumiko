using Yumiko.Application.Forecast;

namespace Yumiko.Application.Tests.Forecast;

public class TemperatureColorTests
{
    [Theory]
    [InlineData(-40, 0x5B6EE1)]
    [InlineData(-0.1, 0x5B6EE1)]
    [InlineData(0, 0x3498DB)]
    [InlineData(9.9, 0x3498DB)]
    [InlineData(10, 0x1ABC9C)]
    [InlineData(18, 0x2ECC71)]
    [InlineData(25, 0xF1C40F)]
    [InlineData(30, 0xE67E22)]
    [InlineData(34.9, 0xE67E22)]
    [InlineData(35, 0xE74C3C)]
    [InlineData(50, 0xE74C3C)]
    public void FromCelsius_MapsEachBandToItsColor(double temperature, int expected) =>
        Assert.Equal(expected, TemperatureColor.FromCelsius((decimal)temperature));
}
