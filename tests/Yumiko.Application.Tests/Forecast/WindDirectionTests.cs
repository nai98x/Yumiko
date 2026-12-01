using Yumiko.Application.Forecast;
using Yumiko.Model.Enum;

namespace Yumiko.Application.Tests.Forecast;

public class WindDirectionTests
{
    [Theory]
    [InlineData(0, CompassPoint.North)]
    [InlineData(22, CompassPoint.North)]
    [InlineData(23, CompassPoint.NorthEast)]
    [InlineData(45, CompassPoint.NorthEast)]
    [InlineData(90, CompassPoint.East)]
    [InlineData(135, CompassPoint.SouthEast)]
    [InlineData(180, CompassPoint.South)]
    [InlineData(225, CompassPoint.SouthWest)]
    [InlineData(240, CompassPoint.SouthWest)]
    [InlineData(250, CompassPoint.West)]
    [InlineData(270, CompassPoint.West)]
    [InlineData(315, CompassPoint.NorthWest)]
    [InlineData(337, CompassPoint.NorthWest)]
    [InlineData(338, CompassPoint.North)]
    [InlineData(360, CompassPoint.North)]
    [InlineData(-90, CompassPoint.West)]
    public void FromDegrees_RoundsToNearestPoint(int degrees, CompassPoint expected) =>
        Assert.Equal(expected, WindDirection.FromDegrees(degrees));

    [Theory]
    [InlineData(CompassPoint.North, CompassPoint.South)]
    [InlineData(CompassPoint.NorthEast, CompassPoint.SouthWest)]
    [InlineData(CompassPoint.East, CompassPoint.West)]
    [InlineData(CompassPoint.SouthEast, CompassPoint.NorthWest)]
    [InlineData(CompassPoint.South, CompassPoint.North)]
    [InlineData(CompassPoint.SouthWest, CompassPoint.NorthEast)]
    [InlineData(CompassPoint.West, CompassPoint.East)]
    [InlineData(CompassPoint.NorthWest, CompassPoint.SouthEast)]
    public void Opposite_ReturnsThePointAcross(CompassPoint point, CompassPoint expected) =>
        Assert.Equal(expected, WindDirection.Opposite(point));
}
