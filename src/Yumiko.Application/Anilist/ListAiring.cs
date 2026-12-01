using Yumiko.Model.Entities.Anilist;

namespace Yumiko.Application.Anilist;

public static class ListAiring
{
    /// <summary>
    /// The next episode of each media that airs inside the window, soonest first. Only the next episode is
    /// known per media, so a show airing twice in the window shows up once.
    /// </summary>
    public static List<AiringSchedule> Upcoming(IEnumerable<Media> media, long from, long to, bool includeAdult) =>
    [
        .. media
            .Where(m => includeAdult || !m.IsAdult)
            .Where(m => m.NextAiringEpisode is { } next && next.AiringAt > from && next.AiringAt < to)
            .DistinctBy(m => m.Id)
            .Select(m => new AiringSchedule { AiringAt = m.NextAiringEpisode!.AiringAt, Episode = m.NextAiringEpisode.Episode, Media = m })
            .OrderBy(s => s.AiringAt)
            .ThenBy(s => s.Media!.Id),
    ];
}
