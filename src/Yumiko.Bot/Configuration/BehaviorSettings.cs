using System.Globalization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Yumiko.Bot.Configuration;

/// <summary>Interactivity timeouts, in seconds.</summary>
public sealed record TimeoutSettings(double General, double Games)
{
    public static TimeoutSettings FromConfiguration(IConfiguration configuration)
    {
        IConfigurationSection section = configuration.GetSection("Timeouts");
        return new TimeoutSettings(
            RequireDouble(section, "General"),
            RequireDouble(section, "Games"));
    }

    private static double RequireDouble(IConfigurationSection section, string key) =>
        double.TryParse(section[key], NumberStyles.Float, CultureInfo.InvariantCulture, out double value)
            ? value
            : throw new InvalidOperationException($"Missing or invalid configuration in appsettings.json: {section.Path}:{key}");
}

public sealed record LogsSettings(long FileSizeBytes, int RetainedFileCount)
{
    public static LogsSettings FromConfiguration(IConfiguration configuration)
    {
        IConfigurationSection section = configuration.GetSection("Logs");
        return new LogsSettings(
            section.GetValue<long?>("FileSizeBytes") ?? 8_388_608,
            section.GetValue<int?>("RetainedFileCount") ?? 50);
    }
}

/// <param name="VoteReminderCooldown">Minimum time between two vote reminders for the same user.</param>
public sealed record TopggSettings(bool Enabled, TimeSpan VoteReminderCooldown)
{
    public static TopggSettings FromConfiguration(IConfiguration configuration)
    {
        IConfigurationSection section = configuration.GetSection("Topgg");
        return new TopggSettings(
            section.GetValue<bool>("Enabled"),
            TimeSpan.FromHours(section.GetValue<double?>("VoteReminderCooldownHours") ?? 24));
    }
}

/// <summary>Gateway health watchdog.</summary>
/// <param name="WatchdogSilenceTimeout">
/// Time without receiving any gateway event after which the process is stopped to be restarted.
/// </param>
public sealed record GatewaySettings(TimeSpan WatchdogCheckInterval, TimeSpan WatchdogSilenceTimeout)
{
    public static GatewaySettings FromConfiguration(IConfiguration configuration)
    {
        IConfigurationSection section = configuration.GetSection("Gateway");
        return new GatewaySettings(
            TimeSpan.FromSeconds(section.GetValue<int?>("WatchdogCheckIntervalSeconds") ?? 30),
            TimeSpan.FromSeconds(section.GetValue<int?>("WatchdogSilenceTimeoutSeconds") ?? 300));
    }
}

/// <summary>Parameters of the media pool that feeds the games, and game rules.</summary>
/// <param name="MediaCacheWarmUpEntries">
/// Entries the media cache needs at startup before the bot is marked as ready; the rest of the
/// crawl keeps running in background.
/// </param>
/// <param name="MediaCachePageDelay">
/// Pause between the pages of the media cache crawl, so it does not drain the AniList rate limit
/// window shared with the commands.
/// </param>
/// <param name="HigherOrLowerPoolSize">
/// How many of the cached media (the top ones by favourites) Higher or Lower draws from; the rest of the
/// cache only feeds the harder trivia difficulties.
/// </param>
/// <param name="HigherOrLowerMinScoreDifference">
/// Minimum score difference (0-10 scale) between the two media of a Higher or Lower round in score mode.
/// </param>
/// <param name="GenrePageDepth">
/// How many pages of a genre, sorted by popularity, the genres trivia draws from.
/// </param>
/// <param name="TriviaHintAt">
/// Fraction of the round time after which the trivia hint shows up. Anything outside (0, 1) turns the hints off.
/// </param>
public sealed record GamesSettings(
    int MediaCachePageFrom,
    int MediaCachePageTo,
    int MediaCacheWarmUpEntries,
    TimeSpan MediaCachePageDelay,
    int AnilistPerPage,
    int RandomPageMax,
    int HigherOrLowerPoolSize,
    double HigherOrLowerMinScoreDifference,
    int GenrePageDepth,
    double TriviaHintAt)
{
    public static GamesSettings FromConfiguration(IConfiguration configuration)
    {
        IConfigurationSection section = configuration.GetSection("Games");
        return new GamesSettings(
            section.GetValue<int?>("MediaCachePageFrom") ?? 1,
            section.GetValue<int?>("MediaCachePageTo") ?? 60,
            section.GetValue<int?>("MediaCacheWarmUpEntries") ?? 200,
            TimeSpan.FromMilliseconds(section.GetValue<int?>("MediaCachePageDelayMilliseconds") ?? 2000),
            section.GetValue<int?>("AnilistPerPage") ?? 25,
            // AniList rejects the query when page * perPage goes over 5000 entries.
            section.GetValue<int?>("RandomPageMax") ?? 5000,
            section.GetValue<int?>("HigherOrLowerPoolSize") ?? 2500,
            section.GetValue<double?>("HigherOrLowerMinScoreDifference") ?? 0.3,
            section.GetValue<int?>("GenrePageDepth") ?? 20,
            section.GetValue<double?>("TriviaHintAt") ?? 0.5);
    }
}

/// <summary>Forecast and provider of <c>/weather</c>.</summary>
/// <param name="ForecastMinEntriesPerDay">
/// 3-hour steps a day needs to be shown when the days are built from steps (OpenWeather): the forecast
/// window cuts the first and last day short.
/// </param>
/// <param name="UpcomingSteps">Steps shown in the upcoming hours section.</param>
/// <param name="UpcomingStepHours">Hours between those steps.</param>
/// <param name="GoogleDailyLimit">
/// Lookups per day answered by Google, the rest go to OpenWeather. Each one spends three requests of the
/// Weather API: 50 a day stay under 5,000 a month, the lowest free tier.
/// </param>
public sealed record WeatherSettings(int ForecastDays, int ForecastMinEntriesPerDay, int UpcomingSteps, int UpcomingStepHours, int GoogleDailyLimit)
{
    public static WeatherSettings FromConfiguration(IConfiguration configuration)
    {
        IConfigurationSection section = configuration.GetSection("Weather");
        return new WeatherSettings(
            section.GetValue<int?>("ForecastDays") ?? 5,
            section.GetValue<int?>("ForecastMinEntriesPerDay") ?? 4,
            section.GetValue<int?>("UpcomingSteps") ?? 5,
            section.GetValue<int?>("UpcomingStepHours") ?? 3,
            section.GetValue<int?>("GoogleDailyLimit") ?? 50);
    }
}

/// <summary>Where the backup script leaves the mark of its last successful run.</summary>
/// <remarks>
/// The path is not in appsettings.json (public repo, and it carries the server user name): it comes
/// from the <c>Backups__StatePath</c> environment variable, like the connection string. It is only
/// required in release: the backup belongs to the deployed bot and the scheduled tasks do not run in
/// debug.
/// </remarks>
public sealed record BackupsSettings(string StatePath)
{
    public static BackupsSettings FromConfiguration(IConfiguration configuration)
    {
        string? path = configuration["Backups:StatePath"];

        if (string.IsNullOrWhiteSpace(path))
        {
            return BotEnvironment.IsDebug
                ? new BackupsSettings(string.Empty)
                : throw new InvalidOperationException(
                    "'Backups:StatePath' is required in release: set it via the Backups__StatePath environment variable");
        }

        return new BackupsSettings(path);
    }
}

public static class BehaviorSettingsExtensions
{
    public static IServiceCollection AddBehaviorSettings(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton(TimeoutSettings.FromConfiguration(configuration));
        services.AddSingleton(LogsSettings.FromConfiguration(configuration));
        services.AddSingleton(TopggSettings.FromConfiguration(configuration));
        services.AddSingleton(GatewaySettings.FromConfiguration(configuration));
        services.AddSingleton(GamesSettings.FromConfiguration(configuration));
        services.AddSingleton(WeatherSettings.FromConfiguration(configuration));
        services.AddSingleton(BackupsSettings.FromConfiguration(configuration));
        return services;
    }
}
