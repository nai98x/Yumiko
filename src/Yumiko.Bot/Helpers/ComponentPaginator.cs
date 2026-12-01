using DSharpPlus.Commands.Processors.SlashCommands;
using DSharpPlus.Entities;
using DSharpPlus.EventArgs;
using DSharpPlus.Interactivity;
using DSharpPlus.Interactivity.EventHandling;
using Yumiko.Application.Anilist;
using Yumiko.Bot.Configuration;
using Yumiko.Bot.Localization;
using Yumiko.Bot.Observability;

namespace Yumiko.Bot.Helpers;

/// <summary>
/// Pages an <see cref="IncrementalPager{T}"/> inside a Components V2 container, with previous/next
/// buttons under the content. When it times out the buttons go away and the last page stays.
/// </summary>
public sealed class ComponentPaginator(InteractivityExtension interactivity, TimeoutSettings timeouts)
{
    private const string PreviousId = "pager-previous";
    private const string NextId = "pager-next";
    private const string PageId = "pager-page";

    public async Task SendAsync<T>(
        SlashCommandContext ctx,
        IncrementalPager<T> pager,
        PagerSlice<T> first,
        Func<PagerSlice<T>, IReadOnlyList<DiscordComponent>> render,
        DiscordLinkButtonComponent? link,
        Loc loc)
    {
        PagerSlice<T> slice = first;
        bool paged = first.HasNext;

        while (true)
        {
            DiscordMessage message = await ctx.EditResponseAsync(Build(render(slice), slice, link, paged, interactive: true, loc));

            if (!paged)
            {
                return;
            }

            InteractivityResult<ComponentInteractionCreatedEventArgs> result =
                await interactivity.WaitForButtonAsync(message, ctx.User, TimeSpan.FromSeconds(timeouts.General)).WaitingForUser();

            if (result.TimedOut)
            {
                await ctx.EditResponseAsync(Build(render(slice), slice, link, paged, interactive: false, loc));
                return;
            }

            int index = result.Result.Id == NextId ? slice.Index + 1 : Math.Max(0, slice.Index - 1);
            slice = await pager.GetPageAsync(index);
        }
    }

    private static DiscordWebhookBuilder Build<T>(
        IReadOnlyList<DiscordComponent> body,
        PagerSlice<T> slice,
        DiscordLinkButtonComponent? link,
        bool paged,
        bool interactive,
        Loc loc)
    {
        List<DiscordComponent> components = [.. body];
        List<DiscordButtonComponent> buttons = [];

        if (paged && interactive)
        {
            buttons.Add(new DiscordButtonComponent(DiscordButtonStyle.Secondary, PreviousId, "◀", disabled: !slice.HasPrevious));
            buttons.Add(new DiscordButtonComponent(DiscordButtonStyle.Primary, PageId, loc.Format(Keys.page_number, slice.Index + 1), disabled: true));
            buttons.Add(new DiscordButtonComponent(DiscordButtonStyle.Secondary, NextId, "▶", disabled: !slice.HasNext));
        }

        if (link is not null)
        {
            buttons.Add(link);
        }

        if (buttons.Count > 0)
        {
            components.Add(new DiscordSeparatorComponent(divider: true, spacing: DiscordSeparatorSpacing.Small));
            components.Add(new DiscordActionRowComponent(buttons));
        }

        return new DiscordWebhookBuilder()
            .EnableV2Components()
            .AddContainerComponent(new DiscordContainerComponent(components, color: YumikoColors.Primary));
    }
}
