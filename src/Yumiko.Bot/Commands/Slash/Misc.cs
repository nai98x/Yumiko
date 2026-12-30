using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using DSharpPlus;
using DSharpPlus.Commands;
using DSharpPlus.Commands.Trees;
using DSharpPlus.Commands.Processors.SlashCommands;
using DSharpPlus.Commands.Processors.SlashCommands.ArgumentModifiers;
using DSharpPlus.Commands.Processors.SlashCommands.Localization;
using DSharpPlus.Entities;
using Yumiko.Application.Forecast;
using Yumiko.Application.Helpers;
using Yumiko.Bot.Commands.Framework;
using Yumiko.Bot.Commands.Framework.Attributes;
using Yumiko.Bot.Commands.Framework.AutoComplete;
using Yumiko.Bot.Configuration;
using Yumiko.Bot.Extensions;
using Yumiko.Bot.Helpers;
using Yumiko.Bot.Localization;
using Yumiko.Bot.Services;
using Yumiko.Model.Entities;
using Yumiko.Model.Enum;
using Yumiko.Model.Interfaces;

namespace Yumiko.Bot.Commands.Slash;

[TestCommand]
public sealed class Misc(
    ILocalizer localizer,
    DiscordBotService discordBotService,
    IWeatherClient weatherClient,
    CountriesCatalog countries,
    IAnimalImageClient animalImageClient,
    BotConfiguration config,
    TopggService topgg,
    WeatherSettings weatherSettings)
{
    private static readonly DiscordPermission[] InvitationPermissions =
    [
        DiscordPermission.ViewChannel,
        DiscordPermission.SendMessages,
        DiscordPermission.SendThreadMessages,
        DiscordPermission.UseExternalEmojis,
    ];

    [Command("ping")]
    [Description("Shows Yumiko's ping")]
    [InteractionLocalizer<ResxInteractionLocalizer>]
    public async Task PingAsync(SlashCommandContext ctx)
    {
        Loc loc = ctx.Loc(localizer);

        if (!await ctx.EnsureBotReadyAsync(discordBotService, loc))
        {
            return;
        }

        await ctx.RespondAsync(new DiscordEmbedBuilder
        {
            Title = "Ping",
            Description = $"🏓 Pong! `{ctx.Client.GetConnectionLatency(ctx.Guild?.Id ?? 0).TotalMilliseconds:0} ms`",
            Color = YumikoColors.Primary,
        });
    }

    [Command("weather")]
    [Description("Shows the weather in a location")]
    [InteractionLocalizer<ResxInteractionLocalizer>]
    public async Task WeatherAsync(
        SlashCommandContext ctx,
        [Parameter("location")] [Description("City where you want to search the weather")] string city,
        [Parameter("country")] [Description("Country where you want to search the weather")] [SlashAutoCompleteProvider<CountriesAutoCompleteProvider>] string country)
    {
        Loc loc = ctx.Loc(localizer);

        if (!await ctx.EnsureBotReadyAsync(discordBotService, loc))
        {
            return;
        }

        await ctx.DeferResponseAsync();

        if (countries.Find(country) is not { } knownCountry)
        {
            await ctx.EditResponseAsync(ErrorEmbed.Create(loc[Keys.error], loc.Format(Keys.country_not_found, country)));
            return;
        }

        string language = loc.IsSpanish ? "es" : "en";
        WeatherReport? report = await weatherClient.GetWeatherAsync(city, knownCountry.Code, language);

        if (report is null)
        {
            await ctx.EditResponseAsync(ErrorEmbed.Create(loc[Keys.error], loc.Format(Keys.location_not_found, city, country)));
            return;
        }

        long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        (Weather weather, WeatherForecast forecast) = report;
        IReadOnlyList<ForecastEntry> upcoming = UpcomingForecast.Next(forecast, now, weatherSettings.UpcomingSteps, weatherSettings.UpcomingStepHours);
        IReadOnlyList<DailyForecast> days = DailyForecastAggregator.Aggregate(forecast, weatherSettings.ForecastDays, weatherSettings.ForecastMinEntriesPerDay);

        await ctx.EditResponseAsync(new DiscordWebhookBuilder()
            .EnableV2Components()
            .AddContainerComponent(new DiscordContainerComponent(WeatherComponents(weather, upcoming, days, now, loc), color: new DiscordColor(TemperatureColor.FromCelsius(weather.Temperature)))));
    }

    private static List<DiscordComponent> WeatherComponents(
        Weather weather,
        IReadOnlyList<ForecastEntry> upcoming,
        IReadOnlyList<DailyForecast> days,
        long now,
        Loc loc)
    {
        // The weather values go unlocalized: they are units, not text.
        CultureInfo ic = CultureInfo.InvariantCulture;

        string? flag = EmojiHelper.CountryFlag(weather.CountryCode);

        string header =
            $"## {loc[Keys.weather_in]} {weather.CityName}{(flag is null ? string.Empty : $" {flag}")}\n" +
            $"{WeatherEmoji.From(weather.Condition, weather.IsNight)} {weather.Description.CapitalizeFirst()}\n" +
            $"### {weather.Temperature.ToString("0.#", ic)} °C\n" +
            $"-# {loc[Keys.feels_like]}: {weather.FeelsLike.ToString("0.#", ic)} °C";

        string details =
            $"🌡️ **{loc[Keys.min_max_temperature]}:** {weather.TemperatureMin.ToString("0.#", ic)} °C - {weather.TemperatureMax.ToString("0.#", ic)} °C\n" +
            $"💧 **{loc[Keys.humidity]}:** {weather.Humidity.ToString(ic)}%\n" +
            $"💨 **{loc[Keys.wind_speed]}:** {weather.WindSpeedKmh.ToString("0", ic)} km/h{WindDirectionLabel(weather.WindDegrees, loc)}\n" +
            $"🌅 **{loc[Keys.sunrise]}:** {SunClock(weather.Sunrise, weather.TimezoneOffset)}  ·  " +
            $"🌇 **{loc[Keys.sunset]}:** {SunClock(weather.Sunset, weather.TimezoneOffset)}";

        List<DiscordComponent> components =
        [
            weather.IconUrl is null
                ? new DiscordTextDisplayComponent(header)
                : new DiscordSectionComponent(header, new DiscordThumbnailComponent(weather.IconUrl)),
            new DiscordSeparatorComponent(divider: true, spacing: DiscordSeparatorSpacing.Small),
            new DiscordTextDisplayComponent(details),
        ];

        if (upcoming.Count > 0)
        {
            string steps = string.Join("  ·  ", upcoming.Select(step =>
                $"`{LocalClock(step.Timestamp, weather.TimezoneOffset)}` {WeatherEmoji.From(step.Condition, step.IsNight)} {Math.Round(step.Temperature).ToString(ic)}°"));

            components.Add(new DiscordSeparatorComponent(divider: true, spacing: DiscordSeparatorSpacing.Small));
            components.Add(new DiscordTextDisplayComponent($"### {loc[Keys.upcoming_hours]}\n{steps}"));
        }

        if (days.Count > 0)
        {
            DateOnly today = DailyForecastAggregator.LocalDate(now, weather.TimezoneOffset);

            List<string> labels = days.Select(day => DayLabel(day.Date, today, loc)).ToList();
            int labelWidth = labels.Max(label => label.Length);

            IEnumerable<string> lines = days.Select((day, i) =>
                $"`{labels[i].PadRight(labelWidth)}` {WeatherEmoji.From(day.Condition)} " +
                $"**{Math.Round(day.TemperatureMax).ToString(ic)}°** / {Math.Round(day.TemperatureMin).ToString(ic)}°  ·  " +
                $"☔ {Math.Round(day.PrecipitationProbability * 100).ToString(ic)}%  ·  {day.Description.CapitalizeFirst()}");

            components.Add(new DiscordSeparatorComponent(divider: true, spacing: DiscordSeparatorSpacing.Small));
            components.Add(new DiscordTextDisplayComponent($"### {loc[Keys.forecast]}\n{string.Join('\n', lines)}"));
        }

        components.Add(new DiscordSeparatorComponent(divider: true, spacing: DiscordSeparatorSpacing.Small));
        components.Add(new DiscordActionRowComponent(
            [new DiscordLinkButtonComponent(weather.SourceUrl, loc.Format(Keys.view_on, weather.Provider is WeatherProvider.Google ? "Google" : "OpenWeather"))]));

        if (weather.Provider is WeatherProvider.Google)
        {
            components.Add(new DiscordTextDisplayComponent(GoogleAttribution(weather.CountryCode, loc)));
        }

        return components;
    }

    // The terms of the Weather API require these texts, plus the local data provider in Japan and South Korea.
    private static string GoogleAttribution(string? countryCode, Loc loc)
    {
        string attribution = $"-# {loc[Keys.weather_attribution_google]}";

        return countryCode switch
        {
            "JP" => $"{attribution}\n-# {loc[Keys.weather_attribution_japan]}",
            "KR" => $"{attribution}\n-# {loc[Keys.weather_attribution_south_korea]}",
            _ => attribution,
        };
    }

    // Sunrise, sunset and days go in the time zone of the location, not in the reader's one.
    private static string WindDirectionLabel(int? degrees, Loc loc)
    {
        if (degrees is not { } value)
        {
            return string.Empty;
        }

        CompassPoint from = WindDirection.FromDegrees(value);
        return $"  ·  🧭 {loc.Format(Keys.wind_direction, loc[CompassKey(from)], loc[CompassKey(WindDirection.Opposite(from))]).CapitalizeFirst()}";
    }

    private static string CompassKey(CompassPoint point) => point switch
    {
        CompassPoint.North => Keys.compass_north,
        CompassPoint.NorthEast => Keys.compass_north_east,
        CompassPoint.East => Keys.compass_east,
        CompassPoint.SouthEast => Keys.compass_south_east,
        CompassPoint.South => Keys.compass_south,
        CompassPoint.SouthWest => Keys.compass_south_west,
        CompassPoint.West => Keys.compass_west,
        CompassPoint.NorthWest => Keys.compass_north_west,
        _ => throw new ArgumentOutOfRangeException(nameof(point), point, null),
    };

    private static string SunClock(long? unixSeconds, int timezoneOffset) =>
        unixSeconds is { } value ? LocalClock(value, timezoneOffset) : "—";

    private static string LocalClock(long unixSeconds, int timezoneOffset) =>
        DailyForecastAggregator.LocalTime(unixSeconds, timezoneOffset).ToString("HH:mm", CultureInfo.InvariantCulture);

    private static string DayLabel(DateOnly date, DateOnly today, Loc loc) =>
        date == today
            ? loc[Keys.today]
            : $"{loc.Culture.DateTimeFormat.GetDayName(date.DayOfWeek).CapitalizeFirst()} {date.Day.ToString("00", CultureInfo.InvariantCulture)}";

    [Command("cat")]
    [Description("Random kitten")]
    [InteractionLocalizer<ResxInteractionLocalizer>]
    public Task CatAsync(SlashCommandContext ctx) =>
        RespondWithAnimalAsync(ctx, AnimalKind.Cat, Keys.random_cat, Keys.random_cat_error, "(๑✪ᆺ✪๑)");

    [Command("dog")]
    [Description("Random dog")]
    [InteractionLocalizer<ResxInteractionLocalizer>]
    public Task DogAsync(SlashCommandContext ctx) =>
        RespondWithAnimalAsync(ctx, AnimalKind.Dog, Keys.random_dog, Keys.random_dog_error, "(❍ᴥ❍ʋ)");

    private async Task RespondWithAnimalAsync(SlashCommandContext ctx, AnimalKind kind, string titleKey, string errorKey, string kaomoji)
    {
        Loc loc = ctx.Loc(localizer);

        if (!await ctx.EnsureBotReadyAsync(discordBotService, loc))
        {
            return;
        }

        await ctx.DeferResponseAsync();

        byte[]? image = await animalImageClient.GetRandomImageAsync(kind);

        if (image is null)
        {
            await ctx.EditResponseAsync(ErrorEmbed.Create(loc[Keys.unknown_error], $"{loc[errorKey]} :c"));
            return;
        }

        await ctx.EditResponseAsync(new DiscordWebhookBuilder()
            .AddEmbed(new DiscordEmbedBuilder
            {
                Title = $"{loc[titleKey]} {kaomoji}",
                ImageUrl = "attachment://image.png",
                Color = YumikoColors.Primary,
            })
            .AddFile("image.png", image.ToMemoryStream()));
    }

    [Command("help")]
    [Description("Help and information about Yumiko")]
    [InteractionLocalizer<ResxInteractionLocalizer>]
    public async Task HelpAsync(SlashCommandContext ctx)
    {
        Loc loc = ctx.Loc(localizer);

        if (!await ctx.EnsureBotReadyAsync(discordBotService, loc))
        {
            return;
        }

        await ctx.DeferResponseAsync();

        string description = Formatter.BlockCode(loc.Format(Keys.bot_about, ctx.Client.CurrentUser.Username)) + "\n";

        IEnumerable<IGrouping<string, Command>> categories = ctx.Extension.Commands.Values
            .Where(IsPublicSlashCommand)
            .GroupBy(Category)
            .OrderBy(category => category.Key, StringComparer.Ordinal);

        foreach (IGrouping<string, Command> category in categories)
        {
            description += $"\n{Formatter.Bold(category.Key)}\n";
            description += string.Concat(category
                .OrderBy(c => c.Name, StringComparer.Ordinal)
                .Select(FormatCommand));
        }

        List<DiscordLinkButtonComponent> buttons =
        [
            new(InvitationUri(ctx), loc[Keys.invite]),
            new(config.Website, loc[Keys.website]),
        ];

        if (topgg.Enabled)
        {
            buttons.Add(new DiscordLinkButtonComponent($"https://top.gg/bot/{ctx.Client.CurrentApplication.Id}/vote", loc[Keys.vote]));
        }

        await ctx.EditResponseAsync(new DiscordWebhookBuilder()
            .AddEmbed(new DiscordEmbedBuilder
            {
                Title = $"{loc[Keys.about]} {ctx.Client.CurrentUser.Username}",
                Description = description.NormalizeDescription(),
                Color = YumikoColors.Primary,
            })
            .AddActionRowComponent(buttons));
    }

    /// <summary>
    /// Only what anybody can type: the context menus are left out because they are not typed, and
    /// so are the commands restricted to the logs guild, which nobody else can run.
    /// </summary>
    private static bool IsPublicSlashCommand(Command command) =>
        DeclaringType(command)?.GetCustomAttribute<LogGuildOnlyAttribute>() is null
        && command.Attributes.OfType<SlashCommandTypesAttribute>().All(a =>
            a.ApplicationCommandTypes.Contains(DiscordApplicationCommandType.SlashCommand));

    /// <summary>
    /// The category is the class the command is declared in, which is what groups <c>/trivia</c> and
    /// <c>/hangman</c> under Games without them being a command group.
    /// </summary>
    private static string Category(Command command) =>
        DeclaringType(command)?.Name ?? command.Name.UppercaseFirst();

    private static Type? DeclaringType(Command command) =>
        command.Method?.DeclaringType ?? command.Subcommands.FirstOrDefault()?.Method?.DeclaringType;

    /// <summary>
    /// A group lists one line per subcommand; a standalone command, a single line.
    /// The context menus are left out: they are not typed, they are used from the context menu.
    /// </summary>
    private static string FormatCommand(Command command)
    {
        if (command.Subcommands.Count == 0)
        {
            return $"{Formatter.InlineCode($"/{command.Name}")} {command.Description}\n";
        }

        return string.Concat(command.Subcommands
            .OrderBy(sub => sub.Name, StringComparer.Ordinal)
            .Select(sub => $"{Formatter.InlineCode($"/{command.Name} {sub.Name}")} {sub.Description}\n"));
    }

    private static string InvitationUri(SlashCommandContext ctx) =>
        ctx.Client.CurrentApplication
            .GenerateOAuthUri(null, new DiscordPermissions(InvitationPermissions), DiscordOAuthScope.Bot, DiscordOAuthScope.ApplicationsCommands)
            .Replace(" ", "%20");
}
