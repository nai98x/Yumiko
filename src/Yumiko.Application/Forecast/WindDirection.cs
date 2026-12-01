using Yumiko.Model.Enum;

namespace Yumiko.Application.Forecast;

public static class WindDirection
{
    /// <param name="degrees">Meteorological direction: where the wind blows from, clockwise from north.</param>
    public static CompassPoint FromDegrees(int degrees)
    {
        int normalized = ((degrees % 360) + 360) % 360;
        return (CompassPoint)((normalized * 2 + 45) / 90 % 8);
    }

    public static CompassPoint Opposite(CompassPoint point) => (CompassPoint)(((int)point + 4) % 8);
}
