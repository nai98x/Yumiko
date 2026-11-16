using Yumiko.Application.Anilist;
using Yumiko.Model.Entities;
using Yumiko.Model.Entities.Anilist;
using Yumiko.Model.Enum;

namespace Yumiko.Application.Tests.Anilist;

public class RecommendationServiceTests
{
    private static User Profile(decimal meanScore, decimal deviation, string language = "ROMAJI") => new()
    {
        Id = 42,
        Name = "nai",
        Options = new ProfileOptions { TitleLanguage = language },
        Statistics = new ProfileStatistics
        {
            Anime = new ProfileStatisticsAnime { MeanScore = meanScore, StandardDeviation = deviation },
            Manga = new ProfileStatisticsManga { MeanScore = meanScore + 1, StandardDeviation = deviation + 1 },
        },
    };

    private static MediaListCollection Collection(int mediaId, int score, int recommendedId, string title) =>
        new()
        {
            Lists =
            [
                new MediaList
                {
                    Entries =
                    [
                        new MediaEntry
                        {
                            MediaId = mediaId,
                            Score = score,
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
                                                Id = recommendedId,
                                                Title = new MediaTitle { Romaji = title },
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

    private static MediaListCollection Seen(int mediaId, params (int Id, MediaType Type, string RelationType)[] relations) => new()
    {
        Lists =
        [
            new MediaList
            {
                Entries =
                [
                    new MediaEntry
                    {
                        MediaId = mediaId,
                        Media = new MediaRecommendations
                        {
                            Relations = new RelationsConnection
                            {
                                Edges = [.. relations.Select(r => new RelationEdge { RelationType = r.RelationType, Node = new RelationNode { Id = r.Id, Type = r.Type } })],
                            },
                        },
                    },
                ],
            },
        ],
    };

    [Fact]
    public async Task GetAsync_WithoutProfileReturnsAnEmptyList()
    {
        FakeAnilistClient client = new()
        {
            Recommendations = (_, _) => (null, null),
        };

        (User? profile, List<AnimeRecommendation> recommendations) =
            await new RecommendationService(client).GetAsync(42, MediaType.ANIME);

        Assert.Null(profile);
        Assert.Empty(recommendations);
    }

    [Fact]
    public async Task GetAsync_WithoutCollectionReturnsTheProfileButNoRecommendations()
    {
        User profile = Profile(7, 1);
        FakeAnilistClient client = new()
        {
            Recommendations = (_, _) => (profile, null),
        };

        (User? returned, List<AnimeRecommendation> recommendations) =
            await new RecommendationService(client).GetAsync(42, MediaType.ANIME);

        Assert.Same(profile, returned);
        Assert.Empty(recommendations);
        Assert.Empty(client.RequestedSeenTypes);
    }

    [Fact]
    public async Task GetAsync_FetchesTheOtherTypeListsToExcludeWhatWasAlreadySeen()
    {
        FakeAnilistClient client = new()
        {
            Recommendations = (_, _) => (Profile(7, 1), Collection(1, 10, 100, "Steins;Gate")),
        };

        await new RecommendationService(client).GetAsync(42, MediaType.ANIME);

        Assert.Equal([MediaType.MANGA], client.RequestedSeenTypes);
    }

    [Fact]
    public async Task GetAsync_ForMangaQueriesTheAnimeLists()
    {
        FakeAnilistClient client = new()
        {
            Recommendations = (_, _) => (Profile(7, 1), Collection(1, 10, 100, "Berserk")),
        };

        await new RecommendationService(client).GetAsync(42, MediaType.MANGA);

        Assert.Equal([MediaType.ANIME], client.RequestedSeenTypes);
    }

    [Fact]
    public async Task GetAsync_ScoresWithTheStatisticsOfTheRequestedType()
    {
        // Anime: mean 7, deviation 1 => adjustedScore (10-7)/1 = 3, weight 2 => 6.
        FakeAnilistClient client = new()
        {
            Recommendations = (_, _) => (Profile(7, 1), Collection(1, 10, 100, "Steins;Gate")),
        };

        (_, List<AnimeRecommendation> recommendations) =
            await new RecommendationService(client).GetAsync(42, MediaType.ANIME);

        AnimeRecommendation recommendation = Assert.Single(recommendations);
        Assert.Equal(100, recommendation.Id);
        Assert.Equal("Steins;Gate", recommendation.Title);
        Assert.Equal(6m, recommendation.Score);
    }

    [Fact]
    public async Task GetAsync_DropsWhatTheUserAlreadyHasInTheOtherTypeList()
    {
        FakeAnilistClient client = new()
        {
            Recommendations = (_, _) => (Profile(7, 1), Collection(1, 10, 100, "Steins;Gate")),
            SeenMediaRelations = (_, _) => Seen(100),
        };

        (_, List<AnimeRecommendation> recommendations) =
            await new RecommendationService(client).GetAsync(42, MediaType.ANIME);

        Assert.Empty(recommendations);
    }

    [Fact]
    public async Task GetAsync_DropsTheMangaOfAnAnimeTheUserAlreadyWatched()
    {
        FakeAnilistClient client = new()
        {
            Recommendations = (_, _) => (Profile(7, 1), Collection(1, 10, 30011, "Naruto")),
            SeenMediaRelations = (_, _) => Seen(20, (30011, MediaType.MANGA, "SOURCE")),
        };

        (_, List<AnimeRecommendation> recommendations) =
            await new RecommendationService(client).GetAsync(42, MediaType.MANGA);

        Assert.Empty(recommendations);
    }

    [Fact]
    public async Task GetAsync_WithZeroDeviationRecommendsNothing()
    {
        FakeAnilistClient client = new()
        {
            Recommendations = (_, _) => (Profile(7, 0), Collection(1, 10, 100, "Steins;Gate")),
        };

        (User? profile, List<AnimeRecommendation> recommendations) =
            await new RecommendationService(client).GetAsync(42, MediaType.ANIME);

        Assert.NotNull(profile);
        Assert.Empty(recommendations);
    }
}
