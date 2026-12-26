// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// Ctrl+K: type to find a page, app, project, skill or plugin, or an action (Rescan, Add project…). ↑↓ choose, Enter opens, Esc closes.
/// Drawn over the window; clicking outside closes it.
/// </summary>
internal class CommandPalette(Ctx x, Panel layer, Action<string> go)
{
    private const double TopOffset = 72;   // the palette opens below the title bar, like a search box
    private sealed record Entry(string Icon, string Title, string Sub, Action Run, bool First = false);

    private readonly TextBox _box = SearchBox(T.Get("palette.hint"), Sizes.LargeControl);
    private readonly StackPanel _list = new() { Spacing = Space.XXS };
    private List<Entry> _all = [], _shown = [];
    private int _pick;
    private bool _wired;
    public bool IsOpen => layer.Children.Any(c => c.IsHitTestVisible);   // one still fading out no longer counts

    public void Open()
    {
        if (IsOpen)
        {
            _box.Focus();
            return;
        }
        if (!_wired)
        {
            _wired = true;
            _box.TextChanged += (_, _) =>
            {
                _pick = 0;
                Filter();
            };
            _box.KeyDown += Keys;
        }
        _all = Entries();
        _box.Text = "";
        Filter();
        var card = new Border
        {
            Width = Widths.DialogL,
            MaxHeight = Heights.ViewerL,
            VerticalAlignment = VerticalAlignment.Top,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, TopOffset, 0, 0),
            CornerRadius = new CornerRadius(Radius.XL),
            BoxShadow = Theme.PopupShadow(Application.Current?.ActualThemeVariant == Avalonia.Styling.ThemeVariant.Dark),
            BorderThickness = new Thickness(Stroke.Thin),
            Padding = new Thickness(Space.L),
            Child = new DockPanel
            {
                Children = { _box.Free().With(b =>
                {
                    DockPanel.SetDock(b, Dock.Top);
                    b.Margin = new Thickness(0, 0, 0, Space.L);
                }), new ScrollViewer { Content = _list.Free() } }
            }
        }.Themed(Border.BackgroundProperty, Surface).Themed(Border.BorderBrushProperty, BorderKey);
        card.PointerPressed += (_, e) => e.Handled = true;   // clicks inside do not close it
        var dim = new Border { Child = card }.Themed(Border.BackgroundProperty, ScrimKey);
        dim.PointerPressed += (_, _) => Close();
        layer.Children.Add(dim);
        Motion.Enter(dim, Duration.Fast);
        Motion.Enter(card, Duration.Fast, scale: ZoomFrom);
        _box.Focus();
    }

    private const double ZoomFrom = .96;

    /// <summary>Fades the palette out, then takes it away; clicks go through it while it fades.</summary>
    public void Close()
    {
        foreach (var dim in layer.Children.Where(c => c.IsHitTestVisible).ToList())
        {
            dim.IsHitTestVisible = false;
            Fire.Forget(GoneAsync(dim));
        }
    }

    private async Task GoneAsync(Control dim)
    {
        await Motion.Leave(dim, Duration.Faster);
        layer.Children.Remove(dim);
    }

    private List<Entry> Entries()
    {
        var (page, action) = (T.Get("palette.page"), T.Get("palette.action"));
        var e = new List<Entry>
        {
            new("board", T.Get("dashboard.title"), page, () => go("Dashboard"), First: true),
            new("apps", T.Get("apps.title"), page, () => go("Apps"), First: true),
            new("puzzle_piece", T.Get("kind.plugins"), page, () => go("Plugin"), First: true),
            new("sparkle", T.Get("kind.skills"), page, () => go("Skill"), First: true),
            new("prompt", T.Get("kind.commands"), page, () => go("Command"), First: true),
            new("bot", T.Get("kind.agents"), page, () => go("Agent"), First: true),
            new("server", T.Get("servers.title"), page, () => go("Mcp"), First: true),
            new("arrow_sync", T.Get("sync.title"), page, () => go("Setup"), First: true),
            new("flash", T.Get("hooks.title"), page, () => go("Hooks"), First: true),
            new("shield", T.Get("permissions.title"), page, () => go("Permissions"), First: true),
            new("data_pie", T.Get("usage.title"), page, () => go("Usage"), First: true),
            new("brain_circuit", T.Get("models.title"), page, () => go("Models"), First: true),
            new("document_text", T.Get("logs.title"), page, () => go("Logs"), First: true),
            new("stethoscope", T.Get("health.title"), page, () => go("Health"), First: true),
            new("folder", T.Get("projects.title"), page, () => go("Projects"), First: true),
            new("history", T.Get("history.title"), T.Get("settings.title"), () => go("Settings:History")),
            new("globe", T.Get("settings.page.language"), T.Get("settings.title"), () => go(LanguageSection.Page)),
            new("settings", T.Get("settings.title"), page, () => go("Settings"), First: true),
            new("scan_text", T.Get("palette.rescan"), action, x.Rescan, First: true),
            new("folder_add", T.Get("projects.add"), action, x.AddProject, First: true),
            new("search", T.Get("projects.find"), action, x.FindProjects, First: true),
            new("add", T.Get("apps.add"), action, x.AddApp, First: true),
        };
        foreach (var a in x.ShownApps.OrderBy(a => a.Name))
        {
            e.Add(new(Icons.ForCategory(a.Category), a.Name, T.Get(a.Installed ? "palette.app" : "palette.app.missing"), () => go("App:" + a.Id)));
        }

        foreach (var d in x.ShownDefs.Where(d => d.Logs.Count > 0))
        {
            e.Add(new("document_text", T.Get("palette.logs", ("app", d.Name)), T.Get("logs.title"), () => go("Logs:" + d.Id)));
        }

        foreach (var p in Ctx.ByName(x.S.Projects))
        {
            e.Add(new("folder", Ctx.ProjectName(p), T.Get("palette.project", ("path", p)), () => go("Project:" + p)));
        }

        foreach (var i in x.S.Items.Where(i => i.Kind is "Skill" or "Plugin" or "Command" or "Agent").OrderBy(i => i.Name, StringComparer.OrdinalIgnoreCase))
        {
            e.Add(new(i.Kind switch { "Plugin" => "puzzle_piece", "Skill" => "sparkle", _ => "bot" }, i.Name, T.Get("palette.item", ("kind", KindName(i.Kind)), ("source", i.Source), ("level", Levels.Name(i.Level))), () => x.Open(i)));
        }

        return e;
    }

    /// <summary>"Skill": what one item is.</summary>
    private static string KindName(string kind) => kind switch
    {
        "Plugin" => T.Get("kind.plugin"),
        "Skill" => T.Get("kind.skill"),
        "Command" => T.Get("kind.command"),
        _ => T.Get("kind.agent")
    };

    private void Filter()
    {
        var q = (_box.Text ?? "").Trim();
        _shown = [.. (q == "" ? _all.Take(12) : _all.Where(e => e.Title.Contains(q, StringComparison.OrdinalIgnoreCase) || e.Sub.Contains(q, StringComparison.OrdinalIgnoreCase))
            .OrderBy(e => e.Title.StartsWith(q, StringComparison.OrdinalIgnoreCase) ? 0 : e.Title.Contains(q, StringComparison.OrdinalIgnoreCase) ? 1 : 2)
            .ThenBy(e => e.First ? 0 : 1).Take(40))];
        _pick = Math.Clamp(_pick, 0, Math.Max(0, _shown.Count - 1));
        _list.Children.Clear();
        for (var i = 0; i < _shown.Count; i++)
        {
            var en = _shown[i];
            var at = i;
            var row = new Border
            {
                CornerRadius = new CornerRadius(Radius.M),
                Padding = new Thickness(Space.L, Space.S),
                Cursor = Hand,
                Background = Brushes.Transparent,
                Child = Row(Icon(en.Icon, IconSize.S).Themed(Avalonia.Controls.Documents.TextElement.ForegroundProperty, Muted), Txt(en.Title, TextSize.Body, true), Txt(en.Sub, TextSize.Description, false, Muted))
            };
            if (i == _pick)
            {
                row.Themed(Border.BackgroundProperty, Selected);
            }

            row.PointerReleased += (_, _) =>
            {
                _pick = at;
                Run();
            };
            _list.Children.Add(row);
        }
        if (_shown.Count == 0)
        {
            _list.Children.Add(Txt(T.Get("table.empty"), TextSize.Description, false, Muted).With(t => t.Margin = new Thickness(Space.L, Space.S)));
        }
    }

    private void Keys(object? s, KeyEventArgs e)
    {
        if (e.Key == Key.Down)
        {
            _pick = Math.Min(_pick + 1, _shown.Count - 1);
            Filter();
            e.Handled = true;
        }
        else if (e.Key == Key.Up)
        {
            _pick = Math.Max(_pick - 1, 0);
            Filter();
            e.Handled = true;
        }
        else if (e.Key == Key.Enter)
        {
            Run();
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            Close();
            e.Handled = true;
        }
    }

    private void Run()
    {
        if (_pick < 0 || _pick >= _shown.Count)
        {
            return;
        }

        var en = _shown[_pick];
        Close();
        en.Run();
    }
}
