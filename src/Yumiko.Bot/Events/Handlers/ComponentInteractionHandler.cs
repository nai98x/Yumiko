using DSharpPlus;
using DSharpPlus.Entities;
using DSharpPlus.EventArgs;
using Microsoft.Extensions.Logging;
using Yumiko.Application.Games;
using Yumiko.Bot.Configuration;
using Yumiko.Bot.Games;
using Yumiko.Bot.Localization;
using Yumiko.Bot.Services.State;
using Yumiko.Model.Enum;

namespace Yumiko.Bot.Events.Handlers;

/// <summary>
/// Routes the component interactions Interactivity does not handle: the poll votes and the
/// trivia buttons. The rest are acknowledged so Discord does not show "the interaction failed".
/// </summary>
public sealed class ComponentInteractionHandler(
    PollState pollState,
    TriviaState triviaState,
    ILocalizer localizer,
    TimeoutSettings timeouts,
    ILogger<ComponentInteractionHandler> logger)
{
    public const string PollSelectPrefix = "poll-select-";

    public async Task Handle(DiscordClient client, ComponentInteractionCreatedEventArgs args)
    {
        try
        {
            if (args.Id.StartsWith(PollSelectPrefix, StringComparison.Ordinal))
            {
                await HandlePollVoteAsync(args);
                return;
            }

            if (args.Id.StartsWith(TriviaCustomIds.CancelPrefix, StringComparison.Ordinal))
            {
                await HandleTriviaCancelAsync(args);
                return;
            }

            if (args.Id.StartsWith(TriviaCustomIds.JoinPrefix, StringComparison.Ordinal)
                || args.Id.StartsWith(TriviaCustomIds.LeavePrefix, StringComparison.Ordinal)
                || args.Id.StartsWith(TriviaCustomIds.StartPrefix, StringComparison.Ordinal))
            {
                await HandleTriviaLobbyAsync(args);
                return;
            }

            if (args.Id.StartsWith(TriviaCustomIds.RoundPrefix, StringComparison.Ordinal))
            {
                await HandleRoundAnswerAsync(args);
                return;
            }

            // Interactivity already takes care of the components a command is waiting for; here it is only
            // about avoiding Discord marking the interaction as failed.
            if (!args.Id.StartsWith("modal-", StringComparison.Ordinal) && !args.Id.StartsWith("cancel-", StringComparison.Ordinal))
            {
                await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.DeferredMessageUpdate);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error handling the component interaction {Id}", args.Id);
        }
    }

    private async Task HandlePollVoteAsync(ComponentInteractionCreatedEventArgs args)
    {
        Loc loc = localizer.For(args.Interaction.Locale);

        string pollId = args.Id[PollSelectPrefix.Length..];
        Poll? poll = pollState.Get(pollId);
        string option = args.Values[0];

        if (poll is null || !poll.Vote(args.User.Id, option))
        {
            await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.DeferredMessageUpdate);
            return;
        }

        await args.Interaction.CreateResponseAsync(
            DiscordInteractionResponseType.ChannelMessageWithSource,
            new DiscordInteractionResponseBuilder().AddEmbed(new DiscordEmbedBuilder
            {
                Title = loc[Keys.voted],
                Description = loc.Format(Keys.you_voted_to, option),
                Color = DiscordColor.Green,
            }).AsEphemeral());
    }

    /// <summary>Only whoever opened the match can cancel it.</summary>
    private async Task HandleTriviaCancelAsync(ComponentInteractionCreatedEventArgs args)
    {
        if (args.Guild is null || triviaState.Get(args.Guild.Id, args.Channel.Id) is not { } trivia)
        {
            await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.DeferredMessageUpdate);
            return;
        }

        if (trivia.CreatedBy?.Id != args.User.Id)
        {
            await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.DeferredMessageUpdate);
            return;
        }

        trivia.Canceled = true;
        Loc loc = localizer.For(args.Interaction.Locale);

        await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.DeferredMessageUpdate);
        await args.Interaction.CreateFollowupMessageAsync(new DiscordFollowupMessageBuilder()
            .AsEphemeral()
            .AddEmbed(new DiscordEmbedBuilder
            {
                Title = loc[Keys.you_have_cancelled_the_game],
                Color = DiscordColor.Red,
            }));
    }

    /// <summary>
    /// A roster change redraws the lobby in the response to the click itself: editing it as a followup would go
    /// through the rate limit bucket DSharpPlus shares among the followup edits of the whole bot. The start is
    /// drawn by the runner.
    /// </summary>
    private async Task HandleTriviaLobbyAsync(ComponentInteractionCreatedEventArgs args)
    {
        if (args.Guild is null || triviaState.Get(args.Guild.Id, args.Channel.Id) is not { Lobby: { } lobby } trivia)
        {
            await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.DeferredMessageUpdate);
            return;
        }

        Loc loc = localizer.For(args.Interaction.Locale);

        (string? error, bool rosterChanged) = args.Id switch
        {
            _ when args.Id.StartsWith(TriviaCustomIds.JoinPrefix, StringComparison.Ordinal) => lobby.Join(args.User.Id) switch
            {
                TriviaLobbyJoinResult.AlreadyJoined => (loc[Keys.already_joined], false),
                TriviaLobbyJoinResult.NotOpen => (loc[Keys.game_already_started], false),
                _ => (null, true),
            },
            _ when args.Id.StartsWith(TriviaCustomIds.LeavePrefix, StringComparison.Ordinal) => lobby.Leave(args.User.Id) switch
            {
                TriviaLobbyLeaveResult.IsOwner => (loc[Keys.owner_cannot_leave], false),
                TriviaLobbyLeaveResult.Left => (null, true),
                _ => (null, false),
            },
            _ => lobby.Start(args.User.Id) switch
            {
                TriviaLobbyStartResult.NotOwner => (loc.Format(Keys.only_owner_can_start, trivia.CreatedBy?.Mention ?? "-"), false),
                _ => ((string?)null, false),
            },
        };

        // A click racing the start must not put the buttons back on a lobby that is already closed.
        if (rosterChanged && lobby.Status == TriviaLobbyStatus.Open)
        {
            await args.Interaction.CreateResponseAsync(
                DiscordInteractionResponseType.UpdateMessage,
                new DiscordInteractionResponseBuilder()
                    .AddEmbed(TriviaLobbyView.Embed(lobby, trivia.Title ?? "", timeouts.General, trivia.Loc))
                    .AddActionRowComponent(TriviaLobbyView.Buttons(trivia.Loc)));
            return;
        }

        if (error is null)
        {
            await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.DeferredMessageUpdate);
            return;
        }

        await args.Interaction.CreateResponseAsync(
            DiscordInteractionResponseType.ChannelMessageWithSource,
            new DiscordInteractionResponseBuilder().AsEphemeral().AddEmbed(new DiscordEmbedBuilder
            {
                Title = error,
                Color = DiscordColor.Red,
            }));
    }

    private async Task HandleRoundAnswerAsync(ComponentInteractionCreatedEventArgs args)
    {
        Loc loc = localizer.For(args.Interaction.Locale);
        Trivia? trivia = args.Guild is null ? null : triviaState.Get(args.Guild.Id, args.Channel.Id);

        if (trivia is null)
        {
            await args.Interaction.CreateResponseAsync(
                DiscordInteractionResponseType.ChannelMessageWithSource,
                new DiscordInteractionResponseBuilder().AsEphemeral().AddEmbed(new DiscordEmbedBuilder
                {
                    Title = loc[Keys.error],
                    Description = loc[Keys.no_current_trivia],
                    Color = DiscordColor.Red,
                }));
            return;
        }

        string attempt = args.Id[TriviaCustomIds.RoundPrefix.Length..];

        if (trivia.CurrentRound is not { } round)
        {
            await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.DeferredMessageUpdate);
            return;
        }

        TriviaAttemptResult result = round.State.Attempt(args.User.Id, attempt);

        DiscordEmbedBuilder embed = result switch
        {
            TriviaAttemptResult.Wrong => new DiscordEmbedBuilder
            {
                Title = loc[Keys.wrong_choice],
                Description = trivia.OptionNames.TryGetValue(attempt, out string? name)
                    ? $"{loc[Keys.your_attempt]}: `{name}`"
                    : null,
                Color = DiscordColor.Red,
            },
            TriviaAttemptResult.NotAllowed when trivia.Players == TriviaPlayers.Multiplayer => new DiscordEmbedBuilder
            {
                Title = loc[Keys.not_in_trivia],
                Description = loc[Keys.not_in_trivia_desc],
                Color = DiscordColor.Red,
            },
            TriviaAttemptResult.NotAllowed => new DiscordEmbedBuilder
            {
                Title = loc[Keys.singleplayer_trivia],
                Description = loc.Format(Keys.only_user_can_answer, trivia.CreatedBy?.Mention ?? "-"),
                Color = DiscordColor.Red,
            },
            TriviaAttemptResult.AlreadyTried => new DiscordEmbedBuilder
            {
                Title = loc[Keys.already_tried_round],
                Color = DiscordColor.Red,
            },
            _ => new DiscordEmbedBuilder
            {
                Title = loc[Keys.round_already_over],
                Color = DiscordColor.Orange,
            },
        };

        bool endsRound = result is TriviaAttemptResult.Correct
            || (result is TriviaAttemptResult.Wrong && round.State.IsFinished);

        // The public round message already announces who guessed, and in singleplayer also the miss.
        Task response = result is TriviaAttemptResult.Correct
            || (trivia.Players == TriviaPlayers.Singleplayer && result is TriviaAttemptResult.Wrong)
            ? args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.DeferredMessageUpdate)
            : args.Interaction.CreateResponseAsync(
                DiscordInteractionResponseType.ChannelMessageWithSource,
                new DiscordInteractionResponseBuilder().AsEphemeral().AddEmbed(embed));

        // The runner posts its followups with the command's own token, independent from this response, so the
        // round is resolved without waiting for the acknowledgement to come back.
        if (endsRound)
        {
            ResolveRound(trivia, round, result, args, attempt);
        }

        await response;
    }

    private static void ResolveRound(
        Trivia trivia,
        QuizRound round,
        TriviaAttemptResult result,
        ComponentInteractionCreatedEventArgs args,
        string attempt)
    {
        if (result is TriviaAttemptResult.Correct)
        {
            round.Guesser = args.User;
        }
        // In multiplayer every player missed: no single loser to announce.
        else if (trivia.Players == TriviaPlayers.Singleplayer)
        {
            round.Loser = args.User;
            round.MissedAttempt = trivia.OptionNames.GetValueOrDefault(attempt);
        }

        round.GuessTime = args.Interaction.CreationTimestamp;
        round.Resolve();
    }
}
