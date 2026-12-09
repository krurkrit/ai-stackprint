// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;
using Avalonia.Layout;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// Agents sync page (route Setup), read only: a grid per kind (instruction file, skills, servers) with a column per installed app, headed by its logo; a dot says
/// whether the app has the item, the same as the others, or a different copy (<see cref="SetupCompare"/>). A dot opens the comparison page (<see cref="SetupDiffView"/>).
/// </summary>
internal sealed class SetupSyncView(Ctx x)
{
    private static readonly (string Kind, string Icon)[] _kinds = [(SetupCompare.Instructions, "document_text"), (SetupCompare.Skills, "sparkle"), (SetupCompare.Servers, "server")];
    private bool _onlyDiffs = true;
    private string _query = "";
    private readonly HashSet<string> _off = [];   // apps hidden from the grids
    private SetupGrid? _grid;
    private ContentControl _body = new();

    /// <summary>The page was left: new controls for the next visit (see <see cref="ItemBrowser.Leave"/>).</summary>
    public void Leave() => _body = new();

    public Control Build()
    {
        var head = Head();
        head.Children.Add(H1("Agents sync"));
        var intro = PageIntro.Build("What differs between your apps: instruction files, skills and servers. Nothing is copied or changed here.", "About Agents sync",
            ("Dots", "Green: has it, the same as most apps. Amber: a different copy (or no copy is the most common). Empty ring: the app can have it but has none at this level."),
            ("Compare", "Click a dot to see the copies side by side."),
            ("Same", "The copies hold the same text (line endings and trailing spaces do not count). A skill is its whole folder."),
            ("Servers", "Compared by name and definition; secret values are never shown."));
        var search = SearchBox("Search name").With(b => b.Text = _query).OnPause(q =>
        {
            _query = q.Trim();
            Redraw();
        });
        var only = TraySettings.Switch("Only rows that differ", _onlyDiffs, on =>
        {
            _onlyDiffs = on;
            Redraw();
        });
        _body = new();
        Recompare();
        return Page(head, intro, Row(search, AppFilter(), only), _body.Free());
    }

    private HashSet<string> Installed() => [.. x.ShownApps.Where(a => a.Installed).Select(a => a.Id)];

    private FilterMenu AppFilter() => new("Apps", () => [.. (_grid?.Apps.Values.SelectMany(a => a).Distinct() ?? []).OrderBy(x.AppName, StringComparer.OrdinalIgnoreCase)
        .Select(id => (x.AppName(id), id, _grid!.Rows.Count(r => r.Cells.TryGetValue(id, out var c) && c.State is SyncCell.Same or SyncCell.Differs)))], _off, Redraw);

    private void Recompare() => Busy.Into(_body, "Comparing your apps…", _ => SetupCompare.Build(x.S.Items, x.S.Mcp, x.S.Defs, Installed(), null), grid =>
    {
        _grid = grid;
        return Compose();
    });

    private void Redraw()
    {
        if (_grid != null)
        {
            _body.Content = Compose();
        }
    }

    private Control Compose()
    {
        var grid = _grid!;
        var stack = new StackPanel { Spacing = Space.XXL };
        stack.Children.Add(Wrap(Chip($"{grid.Count(SyncStatus.Differs)} differ", WarningMark), Chip($"{grid.Count(SyncStatus.Missing)} missing somewhere"), Chip($"{grid.Count(SyncStatus.Same)} same", SuccessMark)));

        var any = false;
        foreach (var (kind, icon) in _kinds)
        {
            var columns = grid.Apps[kind].Where(id => !_off.Contains(id)).ToList();
            var rows = grid.Rows.Where(r => r.Kind == kind && (!_onlyDiffs || r.Status != SyncStatus.Same) && r.Name.Contains(_query, StringComparison.OrdinalIgnoreCase)).ToList();
            if (columns.Count > 0 && rows.Count > 0)
            {
                any = true;
                stack.Children.Add(Section(icon, kind, Table(rows, columns)));
            }
        }

        stack.Children.Add(any ? Legend() : Txt(grid.Rows.Count == 0 ? "Nothing to compare here: no app has an instruction file, skills or servers at this level." : "No row to show. Turn off \"Only rows that differ\" or clear the search.", TextSize.Small, false, Muted));
        return stack;
    }

    private static WrapPanel Wrap(params Control[] c)
    {
        var p = new WrapPanel { ItemSpacing = Space.M, LineSpacing = Space.XS };
        p.Children.AddRange(c);
        return p;
    }

    private static Control Legend() => Wrap(Dot(SyncCell.Same), Txt("has it, like most apps", TextSize.Small, false, Muted), Dot(SyncCell.Differs), Txt("a different copy", TextSize.Small, false, Muted),
        Dot(SyncCell.Missing), Txt("none", TextSize.Small, false, Muted));

    private static Border Dot(SyncCell state)
    {
        var dot = new Border { Width = Sizes.SyncDot, Height = Sizes.SyncDot, CornerRadius = Sizes.SyncDotCorner, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        if (state == SyncCell.Missing)
        {
            dot.BorderThickness = Sizes.SyncRing;
            dot.Themed(Border.BorderBrushProperty, BorderKey);
        }
        else
        {
            dot.Themed(Border.BackgroundProperty, state == SyncCell.Same ? SuccessMark : WarningMark);
        }

        return dot;
    }

    /// <summary>One kind: the names down the left, a column per app headed by its logo; it scrolls sideways when the apps do not fit.</summary>
    private Control Table(IReadOnlyList<SetupRow> rows, IReadOnlyList<string> columns)
    {
        var g = new Grid { RowSpacing = Space.XS };
        g.ColumnDefinitions.Add(new ColumnDefinition(Sizes.SyncName, GridUnitType.Pixel));
        foreach (var _ in columns)
        {
            g.ColumnDefinitions.Add(new ColumnDefinition(Sizes.SyncCell, GridUnitType.Pixel));
        }

        g.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        for (var c = 0; c < columns.Count; c++)
        {
            var def = x.S.Def(columns[c]);
            var logo = AppLogo(def?.Logo, def?.Category ?? "agent", Sizes.LogoS);
            logo.HorizontalAlignment = HorizontalAlignment.Center;
            ToolTip.SetTip(logo, x.AppName(columns[c]));
            Avalonia.Automation.AutomationProperties.SetName(logo, x.AppName(columns[c]));
            Put(g, logo, 0, c + 1);
        }

        for (var r = 0; r < rows.Count; r++)
        {
            g.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            var row = rows[r];
            Put(g, Txt(row.Name, TextSize.Body).With(t =>
            {
                t.VerticalAlignment = VerticalAlignment.Center;
                t.TextTrimming = Avalonia.Media.TextTrimming.CharacterEllipsis;
                ToolTip.SetTip(t, row.Name);
            }), r + 1, 0);
            for (var c = 0; c < columns.Count; c++)
            {
                Put(g, Cell(row, columns[c]), r + 1, c + 1);
            }
        }

        return new ScrollViewer { HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled, Content = g };
    }

    private static void Put(Grid g, Control c, int row, int col)
    {
        Grid.SetRow(c, row);
        Grid.SetColumn(c, col);
        g.Children.Add(c);
    }

    private Control Cell(SetupRow row, string app)
    {
        var entry = row.Cells[app];
        var what = entry.State switch
        {
            SyncCell.Differs => $"version {(char)('A' + entry.Version)}, differs",
            SyncCell.Missing => "none",
            _ => row.Versions.Count > 1 ? $"version {(char)('A' + entry.Version)}, like most apps" : "has it, the same everywhere"
        };
        var cell = new Border { Background = Avalonia.Media.Brushes.Transparent, MinHeight = Sizes.CompactControl * 1.4, Cursor = row.Versions.Count > 1 ? Hand : null, Child = Dot(entry.State) };
        ToolTip.SetTip(cell, $"{x.AppName(app)}: {what}");
        Avalonia.Automation.AutomationProperties.SetName(cell, $"{row.Name} in {x.AppName(app)}: {what}");
        if (row.Versions.Count > 1)
        {
            void Open() => x.Go($"Setup:{row.Kind}|{row.Name}");
            cell.PointerReleased += (_, _) => Open();
            cell.Keys(Open);
        }

        return cell;
    }
}
