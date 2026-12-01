using Yumiko.Application.Anilist;
using Yumiko.Model.Entities.Anilist;
using Yumiko.Model.Enum;

namespace Yumiko.Application.Tests.Anilist;

public class RecommendationScoringTests
{
    private static MediaListCollection Collection(params MediaEntry[] entries) =>
        new() { Lists = [new MediaList { Entries = [.. entries] }] };

    private static MediaEntry Entry(int mediaId, int score, params (int Id, string Title, int Rating)[] recommendations) =>
        new()
        {
            MediaId = mediaId,
            Score = score,
            Media = new MediaRecommendations
            {
                Recommendations = new RecommendationsConnection
                {
                    Nodes = [.. recommendations.Select(r => new RecommendationNode
                    {
                        Rating = r.Rating,
                        MediaRecommendation = new Media
                        {
                            Id = r.Id,
                            Title = new MediaTitle { Romaji = r.Title },
                        },
                    })],
                },
            },
        };

    [Fact]
    public void ZeroDeviation_RecommendsNothing()
    {
        var collection = Collection(Entry(1, 10, (100, "Steins;Gate", 50)));

        var result = RecommendationScoring.Score(collection, meanScore: 7, standardDeviation: 0, false, new HashSet<int>());

        Assert.Empty(result);
    }

    [Fact]
    public void NullCollection_RecommendsNothing()
    {
        Assert.Empty(RecommendationScoring.Score(null, 7, 1, false, new HashSet<int>()));
    }

    [Fact]
    public void AccumulatesTheScoreOfSeveralEntriesPointingAtTheSameMedia()
    {
        // adjustedScore = (10 - 7) / 1 = 3 per entry; weight 2 => 6 each one, 12 in total.
        var collection = Collection(
            Entry(1, 10, (100, "Steins;Gate", 50)),
            Entry(2, 10, (100, "Steins;Gate", 50)));

        var result = RecommendationScoring.Score(collection, meanScore: 7, standardDeviation: 1, false, new HashSet<int>());

        var recomendacion = Assert.Single(result);
        Assert.Equal(100, recomendacion.Id);
        Assert.Equal(12m, recomendacion.Score);
    }

    [Fact]
    public void FiltersOutWhatTheUserAlreadyHasInThisList()
    {
        var collection = Collection(
            Entry(1, 10, (100, "Steins;Gate", 50)),
            Entry(100, 9));

        Assert.Empty(RecommendationScoring.Score(collection, 7, 1, false, new HashSet<int>()));
    }

    [Fact]
    public void FiltersOutTheExcludedIdsFromTheOtherTypeList()
    {
        var collection = Collection(Entry(1, 10, (100, "Steins;Gate", 50)));

        Assert.Empty(RecommendationScoring.Score(collection, 7, 1, false, new HashSet<int> { 100 }));
    }

    [Fact]
    public void IgnoresEntriesWithoutAScore()
    {
        var collection = Collection(Entry(1, 0, (100, "Steins;Gate", 50)));

        Assert.Empty(RecommendationScoring.Score(collection, 7, 1, false, new HashSet<int>()));
    }

    [Fact]
    public void IgnoresNodesWithoutARating()
    {
        var collection = Collection(Entry(1, 10, (100, "Steins;Gate", 0)));

        Assert.Empty(RecommendationScoring.Score(collection, 7, 1, false, new HashSet<int>()));
    }

    [Fact]
    public void AppliesTheThresholdOfThree()
    {
        // adjustedScore = (8 - 7) / 1 = 1; weight 2 => 2, below the threshold of 3.
        var justoDebajo = Collection(Entry(1, 8, (100, "A", 50)));
        Assert.Empty(RecommendationScoring.Score(justoDebajo, 7, 1, false, new HashSet<int>()));

        // (9 - 7) / 1 = 2; weight 2 => 4, above the threshold.
        var justoArriba = Collection(Entry(1, 9, (100, "A", 50)));
        Assert.Single(RecommendationScoring.Score(justoArriba, 7, 1, false, new HashSet<int>()));
    }

    [Fact]
    public void SortsByScoreDescending()
    {
        var collection = Collection(
            Entry(1, 10, (100, "Flojo", 50)),
            Entry(2, 10, (200, "Fuerte", 50)),
            Entry(3, 10, (200, "Fuerte", 50)));

        var result = RecommendationScoring.Score(collection, 7, 1, false, new HashSet<int>());

        Assert.Equal([200, 100], result.ConvertAll(r => r.Id));
    }

    [Fact]
    public void UsesTheEnglishTitleOnlyWhenTheProfilePrefersItAndItExists()
    {
        var collection = new MediaListCollection
        {
            Lists =
            [
                new MediaList
                {
                    Entries =
                    [
                        new MediaEntry
                        {
                            MediaId = 1,
                            Score = 10,
                            Media = new MediaRecommendations
                            {
                                Recommendations = new RecommendationsConnection
                                {
                                    Nodes =
                                    [
                                        new RecommendationNode
                                        {
                                            Rating = 50,
                                            MediaRecommendation = new Media
                                            {
                                                Id = 100,
                                                Title = new MediaTitle { Romaji = "Kimi no Na wa", English = "Your Name" },
                                            },
                                        },
                                    ],
                                },
                            },
                        },
                    ],
                },
            ],
        };

        Assert.Equal("Your Name", RecommendationScoring.Score(collection, 7, 1, preferEnglishTitle: true, new HashSet<int>()).Single().Title);
        Assert.Equal("Kimi no Na wa", RecommendationScoring.Score(collection, 7, 1, preferEnglishTitle: false, new HashSet<int>()).Single().Title);
    }

    [Fact]
    public void TheRatingWeightIsAlwaysTwoExceptForRatingOne()
    {
        // 2 - (1 / rating) in integer arithmetic: it gives 1 only with rating 1 and 2 with any other.
        // Changing the weight re-orders the recommendations, so it is pinned here.
        var ratingUno = Collection(Entry(1, 10, (100, "A", 1)));
        var ratingCien = Collection(Entry(1, 10, (100, "A", 100)));

        Assert.Equal(3m, RecommendationScoring.Score(ratingUno, 7, 1, false, new HashSet<int>()).Single().Score);
        Assert.Equal(6m, RecommendationScoring.Score(ratingCien, 7, 1, false, new HashSet<int>()).Single().Score);
    }

    [Fact]
    public void MinimumScore_IsThree()
    {
        // The threshold defines what is shown: lowering it fills the embed with noise, raising it empties it.
        Assert.Equal(3m, RecommendationScoring.MinimumScore);
    }

    private static MediaListCollection Seen(int mediaId, params (int Id, MediaType Type, string RelationType)[] relations) =>
        Collection(new MediaEntry
        {
            MediaId = mediaId,
            Media = new MediaRecommendations
            {
                Relations = new RelationsConnection
                {
                    Edges = [.. relations.Select(r => new RelationEdge { RelationType = r.RelationType, Node = new RelationNode { Id = r.Id, Type = r.Type } })],
                },
            },
        });

    [Fact]
    public void ExcludedFromOtherType_WithoutListExcludesNothing()
    {
        Assert.Empty(RecommendationScoring.ExcludedFromOtherType(null, MediaType.MANGA));
    }

    [Theory]
    [InlineData("SOURCE")]
    [InlineData("ADAPTATION")]
    [InlineData("ALTERNATIVE")]
    public void ExcludedFromOtherType_IncludesTheSeenMediaAndItsSameStoryRelations(string relationType)
    {
        HashSet<int> excluded = RecommendationScoring.ExcludedFromOtherType(
            Seen(20, (30011, MediaType.MANGA, relationType)), MediaType.MANGA);

        Assert.Equal([20, 30011], excluded.Order());
    }

    [Theory]
    [InlineData("SEQUEL")]
    [InlineData("PREQUEL")]
    [InlineData("SPIN_OFF")]
    [InlineData("SIDE_STORY")]
    public void ExcludedFromOtherType_KeepsRelationsThatAreNewContent(string relationType)
    {
        HashSet<int> excluded = RecommendationScoring.ExcludedFromOtherType(
            Seen(20, (30011, MediaType.MANGA, relationType)), MediaType.MANGA);

        Assert.Equal([20], excluded);
    }

    [Fact]
    public void ExcludedFromOtherType_IgnoresRelationsOfAnotherType()
    {
        HashSet<int> excluded = RecommendationScoring.ExcludedFromOtherType(
            Seen(20, (21, MediaType.ANIME, "ALTERNATIVE")), MediaType.MANGA);

        Assert.Equal([20], excluded);
    }

    [Theory]
    [InlineData(3, RecommendationMatch.Good)]
    [InlineData(5.99, RecommendationMatch.Good)]
    [InlineData(6, RecommendationMatch.Great)]
    [InlineData(9.99, RecommendationMatch.Great)]
    [InlineData(10, RecommendationMatch.Excellent)]
    [InlineData(14.99, RecommendationMatch.Excellent)]
    [InlineData(15, RecommendationMatch.Perfect)]
    [InlineData(24.15, RecommendationMatch.Perfect)]
    public void Match_MapsTheScoreToItsLevel(double score, RecommendationMatch expected)
    {
        Assert.Equal(expected, RecommendationScoring.Match((decimal)score));
    }
}
