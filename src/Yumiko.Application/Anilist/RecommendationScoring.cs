using Yumiko.Model.Entities;
using Yumiko.Model.Entities.Anilist;
using Yumiko.Model.Enum;

namespace Yumiko.Application.Anilist;

public static class RecommendationScoring
{
    /// <summary>Minimum accumulated score for a recommendation to be shown.</summary>
    public const decimal MinimumScore = 3;

    /// <summary>
    /// Translates the accumulated score into a match level. A single loved entry contributes around 3
    /// (one standard deviation above the mean, rating weight 2), so the thresholds roughly count how many
    /// strong signals point at the media. Lists with many entries usually top out at 13-16.
    /// </summary>
    public static RecommendationMatch Match(decimal score) => score switch
    {
        >= 15 => RecommendationMatch.Perfect,
        >= 10 => RecommendationMatch.Excellent,
        >= 6 => RecommendationMatch.Great,
        _ => RecommendationMatch.Good,
    };

    /// <summary>
    /// Scores the recommendations hanging from the user list. Each scored entry contributes to its
    /// recommendations an adjusted score <c>(score - meanScore) / stdDev</c>, weighted by the rating
    /// of the node. The ones the user already has in this list or in the other type list are discarded.
    /// </summary>
    /// <param name="collection">User list for the queried type.</param>
    /// <param name="meanScore">Average user score for that type.</param>
    /// <param name="standardDeviation">User standard deviation. If it is 0 there is no way to normalize.</param>
    /// <param name="preferEnglishTitle">Whether the profile has titles configured in English.</param>
    /// <param name="excludedIds">Ids already known through the other type list (see <see cref="ExcludedFromOtherType"/>).</param>
    public static List<AnimeRecommendation> Score(
        MediaListCollection? collection,
        decimal meanScore,
        decimal standardDeviation,
        bool preferEnglishTitle,
        HashSet<int> excludedIds)
    {
        List<AnimeRecommendation> recommendations = [];

        if (standardDeviation == 0 || collection?.Lists is null)
        {
            return recommendations;
        }

        HashSet<int> alreadyInList = [];
        foreach (MediaList list in collection.Lists)
        {
            if (list.Entries is null)
            {
                continue;
            }

            foreach (MediaEntry entry in list.Entries)
            {
                alreadyInList.Add(entry.MediaId);
            }
        }

        Dictionary<int, AnimeRecommendation> byId = [];

        foreach (MediaList list in collection.Lists)
        {
            foreach (MediaEntry entry in list.Entries ?? [])
            {
                if (entry.Score is not > 0 || entry.Media?.Recommendations?.Nodes is null)
                {
                    continue;
                }

                decimal adjustedScore = ((decimal)entry.Score - meanScore) / standardDeviation;

                foreach (RecommendationNode node in entry.Media.Recommendations.Nodes)
                {
                    if (node.MediaRecommendation is null)
                    {
                        continue;
                    }

                    int nodeId = node.MediaRecommendation.Id;
                    int nodeRating = node.Rating;

                    if (nodeRating <= 0 || alreadyInList.Contains(nodeId) || excludedIds.Contains(nodeId))
                    {
                        continue;
                    }

                    if (!byId.TryGetValue(nodeId, out AnimeRecommendation? recommendation))
                    {
                        recommendation = new AnimeRecommendation
                        {
                            Id = nodeId,
                            Title = preferEnglishTitle && node.MediaRecommendation.Title.English != null
                                ? node.MediaRecommendation.Title.English
                                : node.MediaRecommendation.Title.Romaji,
                        };
                        byId[nodeId] = recommendation;
                        recommendations.Add(recommendation);
                    }

                    recommendation.Score += adjustedScore * RatingWeight(nodeRating);
                }
            }
        }

        return [.. recommendations.OrderByDescending(x => x.Score).Where(x => x.Score >= MinimumScore)];
    }

    /// <summary>
    /// Relations that tell the same story in another format: having watched the anime means knowing its
    /// manga and vice versa. Sequels, prequels and spin-offs are left out on purpose: they are new content.
    /// </summary>
    private static readonly HashSet<string> SameStoryRelations = ["SOURCE", "ADAPTATION", "ALTERNATIVE"];

    /// <summary>
    /// Ids to exclude from the <paramref name="targetType"/> recommendations given the user's list of the
    /// other type: the seen media themselves and their same-story relations of <paramref name="targetType"/>.
    /// </summary>
    public static HashSet<int> ExcludedFromOtherType(MediaListCollection? seenOfOtherType, MediaType targetType)
    {
        HashSet<int> excluded = [];

        foreach (MediaEntry entry in (seenOfOtherType?.Lists ?? []).SelectMany(l => l.Entries ?? []))
        {
            excluded.Add(entry.MediaId);

            foreach (RelationEdge edge in entry.Media?.Relations?.Edges ?? [])
            {
                if (edge.Node is not null && edge.Node.Type == targetType && SameStoryRelations.Contains(edge.RelationType))
                {
                    excluded.Add(edge.Node.Id);
                }
            }
        }

        return excluded;
    }

    /// <summary>
    /// Weight a node contributes based on its rating. The division is integer on purpose: it gives 1 with rating 1 and
    /// 2 with any higher rating. Touching it re-orders every recommendation.
    /// </summary>
    private static int RatingWeight(int nodeRating) => 2 - (1 / nodeRating);
}
