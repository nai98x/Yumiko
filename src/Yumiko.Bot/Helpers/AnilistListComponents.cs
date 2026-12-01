using System.Globalization;
using DSharpPlus;
using DSharpPlus.Entities;
using Yumiko.Application.Anilist;
using Yumiko.Bot.Localization;
using Yumiko.Model.Entities.Anilist;
using Yumiko.Model.Enum;
using MediaFormat = Yumiko.Model.Enum.MediaFormat;

namespace Yumiko.Bot.Helpers;

/// <summary>Components V2 pages of the AniList listings: airing schedule and seasonal charts.</summary>
public static class AnilistListComponents
{
    private const int MaxGenres = 4;

    public static IReadOnlyList<DiscordComponent> Airing(PagerSlice<AiringSchedule> slice, int windowDays, bool fromList, string? notice, Loc loc)
    {
        string header =
            $"## 📺 {loc[Keys.airing_schedule]}\n" +
            $"-# {loc.Format(fromList ? Keys.airing_schedule_subtitle_list : Keys.airing_schedule_subtitle, windowDays)}";

        if (notice is not null)
        {
            header += $"\n> ⚠️ {notice}";
        }

        List<DiscordComponent> components = [new DiscordTextDisplayComponent(header)];

        foreach (AiringSchedule schedule in slice.Items)
        {
            if (schedule.Media is not { } media)
            {
                continue;
            }

            string episodes = media.Episodes is { } total ? $"{schedule.Episode}/{total}" : $"{schedule.Episode}";
            string details = Joined([$"{loc[Keys.episode]} **{episodes}**", FormatLabel(media.Format)]);

            string text =
                $"**{Formatter.MaskedUrl(media.Title.Romaji, media.SiteUrl)}**\n" +
                $"{details}\n" +
                $"🕒 {Timestamp(schedule.AiringAt, "f")}  ·  {Timestamp(schedule.AiringAt, "R")}";

            components.Add(new DiscordSeparatorComponent(divider: true, spacing: DiscordSeparatorSpacing.Small));
            components.Add(Entry(text, media.CoverImage?.Large));
        }

        return components;
    }

    public static IReadOnlyList<DiscordComponent> Seasonal(
        PagerSlice<Media> slice,
        int pageSize,
        MediaSeason season,
        int year,
        MediaSort sort,
        Loc loc)
    {
        List<DiscordComponent> components =
        [
            new DiscordTextDisplayComponent(
                $"## {SeasonEmoji(season)} {loc.Format(Keys.seasonal_anime, loc[SeasonKey(season)], year)}\n" +
                $"-# {loc.Format(Keys.sorted_by, loc[SortKey(sort)])}"),
        ];

        int rank = slice.Index * pageSize;

        foreach (Media media in slice.Items)
        {
            rank++;

            List<string> lines = [$"**#{rank}  ·  {Formatter.MaskedUrl(media.Title.Romaji, media.SiteUrl)}**"];

            if (!string.IsNullOrWhiteSpace(media.Title.English)
                && !string.Equals(media.Title.English, media.Title.Romaji, StringComparison.OrdinalIgnoreCase))
            {
                lines.Add($"-# {media.Title.English}");
            }

            Studio? studio = media.Studios?.Nodes?.FirstOrDefault(s => s.IsAnimationStudio != false);
            string?[] info =
            [
                FormatLabel(media.Format),
                media.Episodes is { } episodes ? $"{episodes} {loc[Keys.episodes].ToLower(loc.Culture)}" : null,
                studio is null ? null : $"🎬 {Formatter.MaskedUrl(studio.Name, studio.SiteUrl)}",
            ];
            AddJoined(lines, info);

            string?[] stats =
            [
                media.MeanScore is { } score ? $"⭐ **{score}%**" : null,
                media.Popularity is { } popularity ? $"👥 {popularity.ToString("N0", loc.Culture)}" : null,
            ];
            AddJoined(lines, stats);

            if (media.Genres is { Count: > 0 } genres)
            {
                lines.Add($"🏷️ {string.Join(", ", genres.Take(MaxGenres))}");
            }

            if (media.NextAiringEpisode is { } next)
            {
                lines.Add($"⏳ {loc.Format(Keys.next_episode_airs, next.Episode, Timestamp(next.AiringAt, "R"))}");
            }

            components.Add(new DiscordSeparatorComponent(divider: true, spacing: DiscordSeparatorSpacing.Small));
            components.Add(Entry(string.Join('\n', lines), media.CoverImage?.Large));
        }

        return components;
    }

    public static string SeasonKey(MediaSeason season) => season switch
    {
        MediaSeason.WINTER => Keys.season_winter,
        MediaSeason.SPRING => Keys.season_spring,
        MediaSeason.SUMMER => Keys.season_summer,
        MediaSeason.FALL => Keys.season_fall,
        _ => throw new ArgumentOutOfRangeException(nameof(season), season, null),
    };

    private static string SortKey(MediaSort sort) => sort switch
    {
        MediaSort.POPULARITY_DESC => Keys.sort_popularity,
        MediaSort.SCORE_DESC => Keys.sort_score,
        MediaSort.TRENDING_DESC => Keys.sort_trending,
        MediaSort.FAVOURITES_DESC => Keys.sort_favourites,
        _ => throw new ArgumentOutOfRangeException(nameof(sort), sort, null),
    };

    private static string SeasonEmoji(MediaSeason season) => season switch
    {
        MediaSeason.WINTER => "❄️",
        MediaSeason.SPRING => "🌸",
        MediaSeason.SUMMER => "☀️",
        MediaSeason.FALL => "🍂",
        _ => throw new ArgumentOutOfRangeException(nameof(season), season, null),
    };

    // AniList's own format names, shown as they are, like in the media embed.
    private static string? FormatLabel(MediaFormat? format) => format switch
    {
        MediaFormat.TV => "TV",
        MediaFormat.TV_SHORT => "TV Short",
        MediaFormat.MOVIE => "Movie",
        MediaFormat.SPECIAL => "Special",
        MediaFormat.OVA => "OVA",
        MediaFormat.ONA => "ONA",
        MediaFormat.MUSIC => "Music",
        _ => null,
    };

    private static DiscordComponent Entry(string text, string? cover) =>
        cover is null
            ? new DiscordTextDisplayComponent(text)
            : new DiscordSectionComponent(text, new DiscordThumbnailComponent(cover));

    private static string Joined(IEnumerable<string?> parts) =>
        string.Join("  ·  ", parts.Where(part => part is not null));

    private static void AddJoined(List<string> lines, IEnumerable<string?> parts)
    {
        string line = Joined(parts);

        if (line.Length > 0)
        {
            lines.Add(line);
        }
    }

    // Discord renders these in the time zone and language of whoever reads the message.
    private static string Timestamp(long unixSeconds, string style) =>
        $"<t:{unixSeconds.ToString(CultureInfo.InvariantCulture)}:{style}>";
}
