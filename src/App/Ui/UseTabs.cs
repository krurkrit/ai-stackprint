// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;

namespace AiStackprint.Ui;

/// <summary>The List and Usage tabs of a list page (Skills, Plugins, Servers, Agents, Commands, Hooks), remembered per page.</summary>
internal static class UseTabs
{
    /// <param name="page">The page's name in <see cref="Models.UiState.UseTabs"/>: an item kind, "Mcp" or "Hooks".</param>
    public static bool OnUsage(Ctx x, string page) => x.S.State.UseTabs.Contains(page);

    /// <summary>Back to List, for a link from another page.</summary>
    public static void ToList(Ctx x, string page) => x.S.State.UseTabs.Remove(page);

    /// <summary>The Hooks page on its Usage tab, for a link from another page: its chart shows <paramref name="time"/> or runs.</summary>
    public static void OpenHooks(Ctx x, bool time)
    {
        if (!OnUsage(x, HooksView.UsePage))
        {
            x.S.State.UseTabs.Add(HooksView.UsePage);
        }

        x.S.State.HookTime = time;
        StateStore.Save(x.S.State);
        x.Go(HooksView.UsePage);
    }

    /// <summary>The tab strip and, under it, what <paramref name="fill"/> puts there for the tab chosen: at first, and again on each change.</summary>
    public static Control Build(Ctx x, string page, Action<StackPanel> fill)
    {
        var body = new StackPanel { Spacing = Space.XL };
        var tabs = new TabControl
        {
            ItemsSource = new[] { new TabItem { Header = T.Get("library.tab.list") }, new TabItem { Header = T.Get("item.tab.usage") } },
            SelectedIndex = OnUsage(x, page) ? 1 : 0
        };
        tabs.SelectionChanged += (_, e) =>
        {
            if (e.Source != tabs || tabs.SelectedIndex == 1 == OnUsage(x, page))
            {
                return;
            }

            if (!x.S.State.UseTabs.Remove(page))
            {
                x.S.State.UseTabs.Add(page);
            }

            StateStore.Save(x.S.State);
            body.Children.Clear();
            fill(body);
        };
        fill(body);
        return new StackPanel { Spacing = Space.XL, Children = { tabs, body } };
    }
}
