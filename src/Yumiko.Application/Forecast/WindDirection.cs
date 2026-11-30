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

    /// <summary>Arrow pointing where the wind blows to, the opposite of where it comes from.</summary>
    public static string Arrow(CompassPoint from) => from switch
    {
        CompassPoint.North => "↓",
        CompassPoint.NorthEast => "↙",
        CompassPoint.East => "←",
        CompassPoint.SouthEast => "↖",
        CompassPoint.South => "↑",
        CompassPoint.SouthWest => "↗",
        CompassPoint.West => "→",
        CompassPoint.NorthWest => "↘",
        _ => throw new ArgumentOutOfRangeException(nameof(from), from, null),
    };
}
