// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

internal sealed partial class SetupSyncView
{
    private static WrapPanel Wrap(params Control[] c)
    {
        var p = new WrapPanel { ItemSpacing = Space.M, LineSpacing = Space.XS };
        p.Children.AddRange(c);
        return p;
    }

    private static Control Legend() => Wrap(Dot(SyncCell.Same), Txt(T.Get("sync.legend.same"), TextSize.Description, false, Muted), Dot(SyncCell.Differs), Txt(T.Get("sync.legend.differs"), TextSize.Description, false, Muted),
        Dot(SyncCell.Missing), Txt(T.Get("sync.legend.missing"), TextSize.Description, false, Muted));

    /// <summary>A cell's mark: a green circle (same), an amber circle (different), an empty ring (none).</summary>
    private static Control Dot(SyncCell state)
    {
        var dot = new Border { Width = Sizes.SyncDot, Height = Sizes.SyncDot, CornerRadius = Sizes.SyncDotCorner, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        if (state == SyncCell.Missing)
        {
            dot.BorderThickness = Sizes.SyncRing;
            return dot.Themed(Border.BorderBrushProperty, BorderKey);
        }

        return dot.Themed(Border.BackgroundProperty, state == SyncCell.Same ? SuccessMark : WarningMark);
    }

    private static void Put(Grid g, Control c, int row, int col)
    {
        Grid.SetRow(c, row);
        Grid.SetColumn(c, col);
        g.Children.Add(c);
    }

    /// <summary>
    /// One kind: the name and what differs down the left, then a column per app headed by its logo. App columns have one width in every grid
    /// (Instructions, Skills, MCP servers), however many apps a kind has; the room left over stays empty at the right.
    /// </summary>
    private Control Table(IReadOnlyList<SetupRow> rows, IReadOnlyList<string> columns)
    {
        var g = new Grid { RowSpacing = Space.S };
        g.ColumnDefinitions.Add(new ColumnDefinition(Sizes.SyncName, GridUnitType.Pixel));
        g.ColumnDefinitions.Add(new ColumnDefinition(Sizes.SyncStatus, GridUnitType.Pixel));
        foreach (var _ in columns)
        {
            g.ColumnDefinitions.Add(new ColumnDefinition(Sizes.SyncCell, GridUnitType.Pixel));
        }

        g.ColumnDefinitions.Add(new ColumnDefinition(1, GridUnitType.Star));

        g.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        for (var c = 0; c < columns.Count; c++)
        {
            var def = x.S.Def(columns[c]);
            var logo = AppLogo(def?.Logo, def?.Category ?? "agent", Sizes.LogoS);
            logo.HorizontalAlignment = HorizontalAlignment.Center;
            if (columns[c] == _reference)
            {
                logo.BorderThickness = Sizes.SyncRing;
                logo.Themed(Border.BorderBrushProperty, Accent);
            }

            ToolTip.SetTip(logo, columns[c] == _reference ? T.Get("sync.isReference", ("app", x.AppName(columns[c]))) : x.AppName(columns[c]));
            Avalonia.Automation.AutomationProperties.SetName(logo, x.AppName(columns[c]));
            Put(g, logo, 0, c + 2);
        }

        for (var r = 0; r < rows.Count; r++)
        {
            g.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            var row = rows[r];
            Put(g, Txt(RowName(row.Kind, row.Name), TextSize.Body).With(t =>
            {
                t.VerticalAlignment = VerticalAlignment.Center;
                t.TextTrimming = TextTrimming.CharacterEllipsis;
                ToolTip.SetTip(t, RowName(row.Kind, row.Name));
            }), r + 1, 0);
            Put(g, Txt(Status(row, columns), TextSize.Description, false, Muted).With(t => t.VerticalAlignment = VerticalAlignment.Center), r + 1, 1);
            for (var c = 0; c < columns.Count; c++)
            {
                Put(g, Cell(row, columns[c]), r + 1, c + 2);
            }
        }

        return g;
    }

    private static string Status(SetupRow row, IReadOnlyList<string> columns)
    {
        var missing = columns.Count(id => row.Cells.TryGetValue(id, out var c) && c.State == SyncCell.Missing);
        var parts = new List<string>();
        if (row.Versions.Count > 1)
        {
            parts.Add(T.Get("sync.version", ("count", row.Versions.Count)));
        }

        if (missing > 0)
        {
            parts.Add(T.Get("sync.missing", ("count", missing)));
        }

        return parts.Count == 0 ? T.Get("sync.sameEverywhere") : string.Join(" · ", parts);
    }

    private string RefName(SetupRow row) => row.Reference != null ? T.Get("sync.reference", ("app", x.AppName(row.Reference))) : T.Get("sync.mostCommon");

    private Control Cell(SetupRow row, string app)
    {
        var entry = row.Cells[app];
        var isRef = row.Reference == app;
        var clickable = !isRef && entry.State != SyncCell.Same;
        var tip = isRef ? T.Get("sync.cell.reference", ("app", x.AppName(app)))
            : entry.State == SyncCell.Same ? T.Get("sync.cell.same", ("app", x.AppName(app)), ("reference", RefName(row)))
            : entry.State == SyncCell.Missing ? T.Get("sync.cell.missing", ("app", x.AppName(app)), ("reference", RefName(row)))
            : T.Get("sync.cell.differs", ("app", x.AppName(app)), ("reference", RefName(row)), ("letter", ((char)('A' + entry.Version)).ToString()));
        var cell = new Border { Background = Brushes.Transparent, MinHeight = Sizes.CompactControl * 1.4, Cursor = clickable ? Hand : null, Child = Dot(entry.State) };
        ToolTip.SetTip(cell, tip);
        Avalonia.Automation.AutomationProperties.SetName(cell, RowName(row.Kind, row.Name) + ": " + tip.Replace("\n", ". "));
        if (clickable)
        {
            void Open() => x.Go($"Setup:{row.Kind}|{row.Name}|{app}|{_reference}");
            cell.PointerReleased += (_, _) => Open();
            cell.Keys(Open);
        }

        return cell;
    }
}
