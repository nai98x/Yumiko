using Yumiko.Model.Enum;

namespace Yumiko.Application.Anilist;

public static class AnimeSeasons
{
    /// <summary>
    /// The season follows the broadcast quarters, which is how the seasonal charts are filed: January to
    /// March is winter, April to June spring, July to September summer and October to December fall.
    /// </summary>
    public static (MediaSeason Season, int Year) Of(DateOnly date) =>
        ((MediaSeason)((date.Month - 1) / 3), date.Year);
}
