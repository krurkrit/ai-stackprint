// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Avalonia.Controls;

namespace AiStackprint.Ui;

/// <summary>While Settings is open the side menu lists its subpages: Back to app on top, About at the bottom (where Settings is on the other pages).</summary>
internal partial class MainWindow
{
    internal const string LanguageDot = "language-dot";
    private string _lastSetting = "Appearance", _beforeSettings = "Dashboard";

    private static bool InSettings(string view) => view is "Settings" or "About" || view.StartsWith("Settings:");

    /// <summary>Settings › History: the app's own changes, built by <see cref="HistoryView"/> rather than <see cref="SettingsView"/>.</summary>
    private const string HistoryPage = "Settings:History";

    private string SettingsPage() => _view == "About" ? "About" : _view.StartsWith("Settings:") ? _view[9..] : _lastSetting;

    private void RefreshSettingsNav()
    {
        var nav = new StackPanel { Spacing = Space.XS };
        nav.Children.Add(NavBtn("arrow_left", T.Get("menu.backToApp"), () => Go(_beforeSettings)));
        nav.Children.Add(Section(T.Get("menu.settings")));
        foreach (var (name, icon) in SettingsView.Pages)
        {
            var entry = Go(icon, SettingsView.PageName(name), "Settings:" + name);
            if ("Settings:" + name == LanguageSection.Page && _s.Languages.Updates.Count > 0)
            {
                var updates = T.Get("language.list.updates", ("count", _s.Languages.Updates.Count));
                ((Grid)entry.Content!).Children.Add(W.Dot(W.Accent).With(d =>
                {
                    d.Name = LanguageDot;
                    d.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right;
                    d.Margin = new Avalonia.Thickness(0, 0, _navOpen ? Space.L : Space.XXS, 0);
                }));
                ToolTip.SetTip(entry, updates);
                Avalonia.Automation.AutomationProperties.SetHelpText(entry, updates);
            }

            nav.Children.Add(entry);
        }

        var foot = new StackPanel { Margin = new Avalonia.Thickness(0, Space.L, Space.L, 0), Children = { Go("info", T.Get("settings.page.about"), "About") } };
        UpdateRescan();
        var dock = new DockPanel();
        DockPanel.SetDock(foot, Dock.Bottom);
        dock.Children.Add(foot);
        dock.Children.Add(NavScroll(nav));
        _side.Child = dock;
    }
}
