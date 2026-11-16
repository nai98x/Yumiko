using Newtonsoft.Json;

namespace Yumiko.Infrastructure.Anilist.Responses
{
    using Yumiko.Model.Entities.Anilist;

    public class SeenMediaRelationsResponse
    {
        [JsonProperty("MediaListCollection")]
        public MediaListCollection? MediaListCollection { get; set; }
    }
}
