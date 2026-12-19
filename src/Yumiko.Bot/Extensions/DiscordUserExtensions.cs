using DSharpPlus;
using DSharpPlus.Entities;
using DSharpPlus.Exceptions;

namespace Yumiko.Bot.Extensions;

public static class DiscordUserExtensions
{
    public static string GetDisplayAvatarUrl(this DiscordUser user) =>
        user is DiscordMember member ? member.DisplayAvatarUrl : user.AvatarUrl;

    public static string GetDisplayAvatarUrl(this DiscordUser user, MediaFormat format, ushort size) =>
        user is DiscordMember member ? member.GetGuildAvatarUrl(format, size) : user.GetAvatarUrl(format, size);

    // Users taken from command options (and the members Discord resolves alongside them) come without the
    // server avatar: only a member fetched from the guild carries it.
    public static async Task<DiscordUser> AsGuildMemberAsync(this DiscordUser user, DiscordGuild? guild)
    {
        if (guild is null)
        {
            return user;
        }

        try
        {
            return await guild.GetMemberAsync(user.Id);
        }
        catch (NotFoundException)
        {
            return user;
        }
    }
}
