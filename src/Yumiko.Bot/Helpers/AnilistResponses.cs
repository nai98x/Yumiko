using DSharpPlus.Entities;
using Yumiko.Application.Anilist;
using Yumiko.Bot.Extensions;
using Yumiko.Bot.Localization;
using Yumiko.Model.Entities;
using Yumiko.Model.Entities.Anilist;
using Yumiko.Model.Enum;
using Yumiko.Model.Interfaces;
using Yumiko.Model.Interfaces.Repositories;

namespace Yumiko.Bot.Helpers;

/// <summary>Responses shared by the <c>/anilist</c> slash commands and the context menus.</summary>
public sealed class AnilistResponses(
    IAnilistClient anilist,
    IAnilistUsersRepository anilistUsers,
    RecommendationService recommendationService)
{
    public async Task<DiscordWebhookBuilder> ProfileAsync(DiscordUser user, Loc loc)
    {
        AnilistUserLink? link = await anilistUsers.GetLinkAsync(user.Id);
        User? profile = link is null ? null : await anilist.GetProfileAsync(link.AnilistId);

        if (profile is null)
        {
            return new DiscordWebhookBuilder().AddEmbed(link is null
                ? ErrorEmbed.AnilistProfileNotLinked(loc, user.Mention)
                : ErrorEmbed.AnilistProfileUnavailable(loc, user.Mention));
        }

        return new DiscordWebhookBuilder()
            .AddEmbed(AnilistEmbeds.Profile(profile, loc))
            .AddActionRowComponent(
                new DiscordLinkButtonComponent($"{profile.SiteUrl}", loc[Keys.profile], false, new DiscordComponentEmoji("👤")),
                new DiscordLinkButtonComponent($"{profile.SiteUrl}/animelist", loc[Keys.anime_list], false, new DiscordComponentEmoji("📺")),
                new DiscordLinkButtonComponent($"{profile.SiteUrl}/mangalist", loc[Keys.manga_list], false, new DiscordComponentEmoji("📖")));
    }

    public async Task<DiscordEmbedBuilder> RecommendationsAsync(DiscordUser user, DiscordGuild? guild, MediaType type, Loc loc)
    {
        AnilistUserLink? link = await anilistUsers.GetLinkAsync(user.Id);

        if (link is null)
        {
            return ErrorEmbed.AnilistProfileNotLinked(loc, user.Mention);
        }

        (User? profile, List<AnimeRecommendation> recommendations) = await recommendationService.GetAsync(link.AnilistId, type);

        return profile is null
            ? ErrorEmbed.AnilistProfileUnavailable(loc, user.Mention)
            : AnilistEmbeds.Recommendations(recommendations, profile, await user.AsGuildMemberAsync(guild), type, loc);
    }
}
