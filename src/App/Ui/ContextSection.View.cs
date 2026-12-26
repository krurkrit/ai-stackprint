// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;
using Avalonia.Layout;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

internal partial class ContextSection
{
    private readonly HashSet<string> _offApps = [];   // apps unchecked in the App menu (kept while the same project is shown)

    /// <summary>
    /// "By app" and "By file" as tabs (they are two views of the same files, not a choice of value) with the App filter menu at their right, like the other
    /// pages' filters; the menu and tabs stay while only the list under them is redrawn, so an open menu stays open as its boxes change.
    /// </summary>
    private Control Show(List<(AppDefinitionRef App, ContextReport Report)> reports)
    {
        var shown = reports.Where(r => r.Report.Files.Count > 0 || x.Info(r.App.Id)?.Installed == true).ToList();
        if (shown.Count == 0)
        {
            return Txt(T.Get("context.none"), TextSize.Description, false, Muted);
        }

        _offApps.IntersectWith(shown.Select(r => r.App.Id));
        var body = new ContentControl();
        FilterMenu? menu = null;
        void Fill()
        {
            var picked = shown.Where(r => !_offApps.Contains(r.App.Id)).ToList();
            body.Content = _byFile && Tabs(shown) ? Matrix(picked) : ByApp(picked);
            menu?.Update(shown.Count);
        }

        Fill();
        var tools = new Grid();
        if (Tabs(shown))
        {
            var tabs = new TabControl
            {
                ItemsSource = new[] { new TabItem { Header = T.Get("context.byApp") }, new TabItem { Header = T.Get("context.byFile") } },
                SelectedIndex = _byFile ? 1 : 0
            };
            tabs.SelectionChanged += (_, e) =>
            {
                if (e.Source == tabs)
                {
                    _byFile = tabs.SelectedIndex == 1;
                    Fill();
                }
            };
            tools.Children.Add(tabs);
        }

        if (shown.Count > 1)
        {
            menu = new FilterMenu(T.Get("filter.app"), () => [.. shown.Select(r => (r.App.Name, r.App.Id, r.Report.Files.Count))], _offApps, Fill)
            {
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center
            };
            menu.Update(shown.Count);
            tools.Children.Add(menu);
        }

        return tools.Children.Count == 0 ? body : new StackPanel { Spacing = Space.XL, Children = { tools, body } };
    }

    /// <summary>The By file tab is offered when two apps or more load files here (with one, it is the same list).</summary>
    private static bool Tabs(List<(AppDefinitionRef App, ContextReport Report)> shown) => shown.Count(r => r.Report.Files.Count > 0) > 1;

    private StackPanel ByApp(List<(AppDefinitionRef App, ContextReport Report)> reports)
    {
        var sp = new StackPanel { Spacing = Space.XXXL };
        foreach (var (app, r) in reports)
        {
            sp.Children.Add(App(app, r));
        }

        return sp;
    }
}
