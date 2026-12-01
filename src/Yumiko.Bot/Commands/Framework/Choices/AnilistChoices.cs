using DSharpPlus.Commands.Processors.SlashCommands.ArgumentModifiers;
using Yumiko.Model.Enum;

namespace Yumiko.Bot.Commands.Framework.Choices;

// Presentation enums: they only exist so Discord shows nice labels in the selector.
// The real AniList API values live in Yumiko.Model.Enum, which does not know DSharpPlus.
public enum MediaUserStatusChoice
{
    [ChoiceDisplayName("Current")]
    CURRENT,
    [ChoiceDisplayName("Planning")]
    PLANNING,
    [ChoiceDisplayName("Completed")]
    COMPLETED,
    [ChoiceDisplayName("Dropped")]
    DROPPED,
    [ChoiceDisplayName("Paused")]
    PAUSED,
    [ChoiceDisplayName("Repeating")]
    REPEATING,
}

public enum MediaUserSortChoice
{
    [ChoiceDisplayName("Score")]
    SCORE_DESC,
    [ChoiceDisplayName("Popularity")]
    MEDIA_POPULARITY_DESC,
    [ChoiceDisplayName("Title")]
    MEDIA_TITLE_DESC,
}

public enum MediaTitleTypeChoice
{
    [ChoiceDisplayName("Romaji")]
    ROMAJI,
    [ChoiceDisplayName("English")]
    ENGLISH,
    [ChoiceDisplayName("Native")]
    NATIVE,
}

public enum MediaTypeChoice
{
    [ChoiceDisplayName("Anime")]
    ANIME,
    [ChoiceDisplayName("Manga")]
    MANGA,
}

public enum MediaSeasonChoice
{
    [ChoiceDisplayName("Winter")]
    WINTER,
    [ChoiceDisplayName("Spring")]
    SPRING,
    [ChoiceDisplayName("Summer")]
    SUMMER,
    [ChoiceDisplayName("Fall")]
    FALL,
}

public enum SeasonalSortChoice
{
    [ChoiceDisplayName("Popularity")]
    POPULARITY_DESC,
    [ChoiceDisplayName("Score")]
    SCORE_DESC,
    [ChoiceDisplayName("Trending")]
    TRENDING_DESC,
    [ChoiceDisplayName("Favourites")]
    FAVOURITES_DESC,
}

public static class AnilistChoiceMapper
{
    public static MediaUserStatus ToModel(this MediaUserStatusChoice choice) => (MediaUserStatus)(int)choice;

    public static MediaUserSort ToModel(this MediaUserSortChoice choice) => (MediaUserSort)(int)choice;

    public static MediaTitleType ToModel(this MediaTitleTypeChoice choice) => (MediaTitleType)(int)choice;

    public static MediaType ToModel(this MediaTypeChoice choice) => (MediaType)(int)choice;

    public static MediaSeason ToModel(this MediaSeasonChoice choice) => (MediaSeason)(int)choice;

    public static MediaSort ToModel(this SeasonalSortChoice choice) => (MediaSort)(int)choice;
}
