using Newtonsoft.Json;
using Yumiko.Model.Entities.Anilist;

namespace Yumiko.Infrastructure.Anilist.Responses;

internal sealed class PageInfoResponse
{
    [JsonProperty("hasNextPage")]
    public bool HasNextPage { get; set; }
}

internal sealed class AiringSchedulePageResponse
{
    [JsonProperty("Page")]
    public AiringSchedulePage? Page { get; set; }
}

internal sealed class AiringSchedulePage
{
    [JsonProperty("pageInfo")]
    public PageInfoResponse? PageInfo { get; set; }

    [JsonProperty("airingSchedules")]
    public List<AiringSchedule>? AiringSchedules { get; set; }
}

internal sealed class SeasonalMediaPageResponse
{
    [JsonProperty("Page")]
    public SeasonalMediaPage? Page { get; set; }
}

internal sealed class SeasonalMediaPage
{
    [JsonProperty("pageInfo")]
    public PageInfoResponse? PageInfo { get; set; }

    [JsonProperty("media")]
    public List<Media>? Media { get; set; }
}

internal sealed class WatchingMediaResponse
{
    [JsonProperty("MediaListCollection")]
    public WatchingMediaCollection? MediaListCollection { get; set; }
}

internal sealed class WatchingMediaCollection
{
    [JsonProperty("lists")]
    public List<WatchingMediaList>? Lists { get; set; }
}

internal sealed class WatchingMediaList
{
    [JsonProperty("entries")]
    public List<WatchingMediaEntry>? Entries { get; set; }
}

internal sealed class WatchingMediaEntry
{
    [JsonProperty("media")]
    public Media? Media { get; set; }
}
