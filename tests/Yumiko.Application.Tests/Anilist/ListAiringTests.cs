using Yumiko.Application.Anilist;
using Yumiko.Model.Entities.Anilist;

namespace Yumiko.Application.Tests.Anilist;

public class ListAiringTests
{
    private static Media Media(int id, long? airingAt, bool isAdult = false) => new()
    {
        Id = id,
        Title = new MediaTitle { Romaji = $"Media {id}" },
        IsAdult = isAdult,
        NextAiringEpisode = airingAt is { } at ? new AiringSchedule { AiringAt = at, Episode = id } : null,
    };

    [Fact]
    public void KeepsOnlyTheWindow_SoonestFirst()
    {
        List<AiringSchedule> result = ListAiring.Upcoming(
            [Media(1, 500), Media(2, 150), Media(3, 50), Media(4, 1500), Media(5, null)],
            from: 100, to: 1000, includeAdult: false);

        Assert.Equal([2, 1], result.Select(s => s.Media!.Id));
        Assert.Equal([150L, 500L], result.Select(s => s.AiringAt));
        Assert.Equal([2, 1], result.Select(s => s.Episode));
    }

    [Fact]
    public void Adult_OnlyWhenAllowed()
    {
        Media[] media = [Media(1, 200, isAdult: true), Media(2, 300)];

        Assert.Equal([2], ListAiring.Upcoming(media, 100, 1000, includeAdult: false).Select(s => s.Media!.Id));
        Assert.Equal([1, 2], ListAiring.Upcoming(media, 100, 1000, includeAdult: true).Select(s => s.Media!.Id));
    }

    [Fact]
    public void SameMediaTwice_ShowsUpOnce()
    {
        List<AiringSchedule> result = ListAiring.Upcoming([Media(1, 200), Media(1, 200)], 100, 1000, includeAdult: false);

        Assert.Single(result);
    }
}
