// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

internal partial class MainWindow
{
    /// <summary>Sidebar row: icon + label when open, icon with tooltip when collapsed.</summary>
    private Button NavBtn(string icon, string text, Action a, bool active = false)
    {
        var full = _navOpen;
        var glyph = Icon(icon, IconSize.L);
        var content = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = Space.L,
            Margin = new Thickness(full ? Space.L : 0, 0),
            HorizontalAlignment = full ? HorizontalAlignment.Left : HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Children = { glyph }
        };
        if (full)
        {
            content.Children.Add(new TextBlock
            {
                Text = text,
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            });
        }

        var row = new Grid { Children = { content } };   // the pill sits at the row's left edge, outside the content's margin
        var b = new Button
        {
            Content = row,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            MinHeight = Sizes.NavItem,
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Stretch,
            Padding = new Thickness(0),
            FontWeight = MenuWeight,
            FontSize = Size(TextSize.Body * MenuScale)
        };
        if (MenuFont != null)
        {
            b.FontFamily = MenuFont;
        }

        if (active)
        {
            // Fluent: the selection color behind the entry, accent text and icon, and an accent pill at the left
            b.Themed(BackgroundProperty, Selected).Themed(ForegroundProperty, Accent);
            row.Children.Add(new Border
            {
                Width = Stroke.Indicator,
                Height = Sizes.NavIndicator,
                CornerRadius = new CornerRadius(Radius.Pill),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center
            }.Themed(Border.BackgroundProperty, Accent));
            b.CornerRadius = new CornerRadius(Radius.L);
            Motion.Glide(b, "nav", text);   // the fill glides from the last page's item
        }
        HoverStyle(b);
        if (!full)
        {
            ToolTip.SetTip(b, text);
        }

        b.Click += (_, _) => a();
        return b;
    }

    /// <summary>Pointer over and pressed: the accent (Rescan) button's rest and hover colors (<see cref="AccentHover"/>).</summary>
    private static void HoverStyle(Button b)
    {
        b.CornerRadius = new CornerRadius(Radius.L);
        AccentHover(b);
    }

    private Button Go(string icon, string text, string view) => NavBtn(icon, text, () => Go(view), _view == view || _view.StartsWith(view == "Apps" ? "App:" : view + ":"));

    /// <summary>Views: Dashboard, Apps, App:&lt;id&gt;, Usage:&lt;id&gt; (the same app page, opened from Usage), Plugin, Skill, Command, Agent, Mcp, Usage, Models, Models:&lt;name&gt;, Logs, Logs:&lt;id&gt;, Project:&lt;path&gt;, Health, Settings (opens Settings:&lt;page&gt;), About. Kept in the back/forward history.</summary>
    private void Go(string view)
    {
        if (view == "Settings")
        {
            view = "Settings:" + _lastSetting;   // the menu's Settings button opens the subpage seen last
        }

        if (view != _view)
        {
            _back.Push(_view);
            _forward.Clear();
        }
        Show(view);
    }

    private void Show(string view)
    {
        var rescan = InSettings(_view) && !InSettings(view) && _x.SettingsChanged;
        if (InSettings(view))
        {
            if (!InSettings(_view))
            {
                _beforeSettings = _view;   // where Back to app returns to
            }

            if (view.StartsWith("Settings:"))
            {
                _lastSetting = view[9..];
            }
        }

        _view = view;
        if (rescan)
        {
            _x.SettingsChanged = false;
            Scan();
        }
        else
        {
            Refresh();
        }
    }

    /// <summary>Skills or Plugins page filtered to an app and/or a search text.</summary>
    private void Browse(string kind, string? app, string? query)
    {
        Library(kind).Filter(app, query);
        Go(kind);
    }

    /// <summary>A kind's page showing only the items at one level.</summary>
    private void BrowseLevel(string kind, string level)
    {
        Library(kind).Filter(null, null, level);
        Go(kind);
    }

    /// <summary>The Apps, Plugins or Skills page showing only what has a newer version (the Dashboard's Updates card).</summary>
    private void BrowseUpdates(string kind)
    {
        if (kind == "App")
        {
            _apps.OnlyUpdates();
            Go("Apps");
            return;
        }

        Library(kind).OnlyUpdates();
        Go(kind);
    }

    /// <summary>Opens History showing only one kind of change ("Agents sync").</summary>
    private void BrowseHistory(string change)
    {
        _history.Only(change);
        Go("History");
    }

    /// <summary>The Dashboard's Updates card drawn again, alone (an update check started or ended); false when the Dashboard does not show.</summary>
    private bool RedrawUpdates() => _view == "Dashboard" && _body.Content is Control page && DashboardView.ShowUpdates(page, _x);

    private void OpenSession(string appId, string path)
    {
        _logs.Select(appId, path);
        Go("Logs:" + appId);
    }

    private LibraryView Library(string kind) => kind switch { "Plugin" => _plugins, "Command" => _commands, "Agent" => _agents, _ => _skills };

    /// <summary>Opens a skill, plugin, command or agent on its page with the panel showing it.</summary>
    private void OpenItem(Item i)
    {
        if (i.Kind == "Plugin")
        {
            _plugins.Select(i);
            Go("Plugin");
        }
        else if (i.Kind == "Skill")
        {
            _skills.Select(i);
            Go("Skill");
        }
        else if (i.Kind is "Command" or "Agent")
        {
            Library(i.Kind).Select(i);
            Go(i.Kind);
        }
        else
        {
            Go("App:" + i.App);
        }
    }

    private Control Section(string title) => _navOpen
        ? Txt(title, TextSize.Tiny, false, Muted).With(t => t.Margin = new Thickness(Space.L, Space.XL, 0, Space.XS))
        : new Border
        {
            Height = Stroke.Thin,
            Margin = new Thickness(Space.M, Space.L)
        }.Themed(Border.BackgroundProperty, BorderKey);

    private void RefreshNav()
    {
        if (InSettings(_view))
        {
            RefreshSettingsNav();
            return;
        }

        var nav = new StackPanel { Spacing = Space.XS };   // Fluent: 2 px above and below each entry
        nav.Children.Add(Go("board", "Dashboard", "Dashboard"));
        nav.Children.Add(Go("apps", "Apps", "Apps"));
        nav.Children.Add(Go("puzzle_piece", "Plugins", "Plugin"));
        nav.Children.Add(Go("sparkle", "Skills", "Skill"));
        nav.Children.Add(Go("prompt", "Commands", "Command"));
        nav.Children.Add(Go("bot", "Agents", "Agent"));
        nav.Children.Add(Go("server", "Servers", "Mcp"));
        nav.Children.Add(Go("flash", "Hooks", "Hooks"));
        nav.Children.Add(Go("agents_sync", "Agents sync", "Setup"));
        nav.Children.Add(Go("shield", "Permissions", "Permissions"));
        nav.Children.Add(Go("data_pie", "Usage", "Usage"));
        nav.Children.Add(Go("brain_circuit", "Models", "Models"));
        nav.Children.Add(Go("document_text", "Logs", "Logs"));
        nav.Children.Add(Go("stethoscope", "Health", "Health"));
        nav.Children.Add(Go("history", "History", "History"));
        nav.Children.Add(Section("PROJECTS"));
        foreach (var p in _s.Projects)
        {
            nav.Children.Add(ProjectRow(p));
        }

        nav.Children.Add(NavBtn("folder_add", "Add project folder", AddProject));

        var foot = new StackPanel
        {
            Spacing = Space.M,
            Margin = new Thickness(0, Space.L, 0, 0)
        };
        foot.Children.Add(Go("settings", "Settings", "Settings"));
        UpdateRescan();   // the title bar's button

        var dock = new DockPanel();
        DockPanel.SetDock(foot, Dock.Bottom);
        dock.Children.Add(foot);
        dock.Children.Add(ScrollWithGutter(nav));   // the scroll bar would lie over the menu items
        _side.Child = dock;
    }
}
