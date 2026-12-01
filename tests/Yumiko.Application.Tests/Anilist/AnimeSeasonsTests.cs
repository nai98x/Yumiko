using Yumiko.Application.Anilist;
using Yumiko.Model.Enum;

namespace Yumiko.Application.Tests.Anilist;

public class AnimeSeasonsTests
{
    [Theory]
    [InlineData(1, MediaSeason.WINTER)]
    [InlineData(3, MediaSeason.WINTER)]
    [InlineData(4, MediaSeason.SPRING)]
    [InlineData(6, MediaSeason.SPRING)]
    [InlineData(7, MediaSeason.SUMMER)]
    [InlineData(9, MediaSeason.SUMMER)]
    [InlineData(10, MediaSeason.FALL)]
    [InlineData(12, MediaSeason.FALL)]
    public void Of_FollowsTheBroadcastQuarters(int month, MediaSeason expected)
    {
        (MediaSeason season, int year) = AnimeSeasons.Of(new DateOnly(2026, month, 15));

        Assert.Equal(expected, season);
        Assert.Equal(2026, year);
    }

    [Fact]
    public void Of_December_StaysInTheSameYear()
    {
        Assert.Equal((MediaSeason.FALL, 2026), AnimeSeasons.Of(new DateOnly(2026, 12, 31)));
    }
}
