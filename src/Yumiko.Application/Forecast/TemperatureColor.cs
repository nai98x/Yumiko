namespace Yumiko.Application.Forecast;

public static class TemperatureColor
{
    /// <returns>The color as <c>0xRRGGBB</c>, from cold blues to hot reds.</returns>
    public static int FromCelsius(decimal temperature) => temperature switch
    {
        < 0 => 0x5B6EE1,
        < 10 => 0x3498DB,
        < 18 => 0x1ABC9C,
        < 25 => 0x2ECC71,
        < 30 => 0xF1C40F,
        < 35 => 0xE67E22,
        _ => 0xE74C3C,
    };
}
