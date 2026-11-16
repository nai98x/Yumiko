using DSharpPlus.Entities;
using Yumiko.Application.Games;
using Yumiko.Bot.Extensions;
using Yumiko.Bot.Helpers;
using Yumiko.Bot.Localization;

namespace Yumiko.Bot.Games;

public static class TriviaLobbyView
{
    public static DiscordEmbedBuilder Embed(TriviaLobby lobby, string gameLabel, double timeoutSeconds, Loc loc) =>
        new DiscordEmbedBuilder
        {
            Title = loc[Keys.trivia_lobby],
            Description = $"{loc[Keys.guess_the]} {gameLabel}\n\n" +
                loc.Format(Keys.trivia_lobby_desc, $"<@{lobby.OwnerId}>", timeoutSeconds),
            Color = YumikoColors.Primary,
        }
        .AddField(loc[Keys.players], string.Join("\n", lobby.Players.Select(id => $"<@{id}>")).NormalizeField());

    public static DiscordButtonComponent[] Buttons(Loc loc) =>
    [
        new(DiscordButtonStyle.Primary, $"{TriviaCustomIds.JoinPrefix}{Guid.NewGuid()}", loc[Keys.join]),
        new(DiscordButtonStyle.Secondary, $"{TriviaCustomIds.LeavePrefix}{Guid.NewGuid()}", loc[Keys.leave]),
        new(DiscordButtonStyle.Success, $"{TriviaCustomIds.StartPrefix}{Guid.NewGuid()}", loc[Keys.start_game]),
        new(DiscordButtonStyle.Danger, $"{TriviaCustomIds.CancelPrefix}{Guid.NewGuid()}", loc[Keys.finish_game]),
    ];
}
