using System.Diagnostics;
using DSharpPlus.Commands;
using DSharpPlus.Commands.EventArgs;
using DSharpPlus.Commands.Exceptions;
using DSharpPlus.Commands.Processors.MessageCommands;
using DSharpPlus.Commands.Processors.SlashCommands;
using DSharpPlus.Commands.Processors.TextCommands;
using DSharpPlus.Commands.Processors.UserCommands;
using Serilog.Context;
using Serilog.Core.Enrichers;

namespace Yumiko.Bot.Observability;

public sealed class TracedCommandExecutor : DefaultCommandExecutor
{
    public override async ValueTask ExecuteAsync(CommandContext context, CancellationToken cancellationToken = default)
    {
        string command = context.Command.FullName;
        string type = TypeOf(context);

        using Activity? activity = Telemetry.Source.StartActivity($"command {command}");

        if (activity is not null)
        {
            activity.SetTag("discord.command.name", command);
            activity.SetTag("discord.command.type", type);
            activity.SetTag("discord.user.id", context.User.Id.ToString());
            activity.SetTag("discord.channel.id", context.Channel.Id.ToString());
            activity.SetTag("discord.guild.id", context.Guild?.Id.ToString());
        }

        using IDisposable logContext = LogContext.Push(
            new PropertyEnricher("command", command),
            new PropertyEnricher("command_type", type),
            new PropertyEnricher("user_id", context.User.Id.ToString()),
            new PropertyEnricher("channel_id", context.Channel.Id.ToString()),
            new PropertyEnricher("guild_id", context.Guild?.Id.ToString()));

        Measurement measurement = Measurement.Start();

        try
        {
            await base.ExecuteAsync(context, cancellationToken);
        }
        finally
        {
            Telemetry.RecordWait(activity, measurement);
            Telemetry.CommandDuration.Record(
                measurement.ActiveTime.TotalSeconds,
                new KeyValuePair<string, object?>("command", command),
                new KeyValuePair<string, object?>("type", type),
                new KeyValuePair<string, object?>("outcome", measurement.Outcome));
        }
    }

    protected override ValueTask InvokeCommandErroredEventAsync(CommandsExtension extension, CommandErroredEventArgs eventArgs)
    {
        bool checksFailed = eventArgs.Exception is ChecksFailedException or ParameterChecksFailedException;

        Measurement.Current?.Outcome = checksFailed ? Telemetry.OutcomeChecksFailed : Telemetry.OutcomeError;

        Activity? activity = Activity.Current;
        if (activity?.Source == Telemetry.Source)
        {
            if (checksFailed)
                activity.SetTag("discord.command.checks_failed", true);
            else
                Telemetry.MarkError(activity, eventArgs.Exception);
        }

        return base.InvokeCommandErroredEventAsync(extension, eventArgs);
    }

    private static string TypeOf(CommandContext context) => context switch
    {
        UserCommandContext => "user",
        MessageCommandContext => "message",
        SlashCommandContext => "slash",
        TextCommandContext => "text",
        _ => "other"
    };
}
