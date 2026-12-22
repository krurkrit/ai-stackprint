// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>Flat list with column headers, row dividers, hover and selection. Replaces the old expandable tree.</summary>
internal static partial class Table
{
    internal const string SelectedClass = "selected-row";

    /// <summary>Scrolls the page so the selected row of the table under <paramref name="host"/> is in view (after the next layout, when the rows have their places).</summary>
    internal static void RevealSelected(Control host) =>
        Avalonia.Threading.Dispatcher.UIThread.Post(() => Avalonia.VisualTree.VisualExtensions.GetVisualDescendants(host).OfType<Control>().FirstOrDefault(c => c.Classes.Contains(SelectedClass))?.BringIntoView(),
            Avalonia.Threading.DispatcherPriority.Loaded);

    /// <summary>
    /// A list with more rows than this is built for the part on screen only (<see cref="VirtualRows"/>); a shorter one builds every row.
    /// Set at start from the setting <c>virtualListRows</c> (default/settings.json).
    /// </summary>
    public static int VirtualFrom { get; set; } = 60;

    /// <summary>The narrowest the table can be drawn: fixed columns in full, star columns at their minimum, and the gaps. Below this a page offers a horizontal scroll bar (<see cref="Scrollable"/>).</summary>
    public static double MinWidth(Col[] cols)
    {
        double sum = Space.L * 2 + Space.L * (cols.Length - 1);   // the row's padding and the gaps between columns
        foreach (var c in cols)
        {
            sum += double.TryParse(c.Width, System.Globalization.CultureInfo.InvariantCulture, out var px) ? Size(px) : Size(Math.Max(c.Min, Sizes.StarMin));
        }

        return sum;
    }

    /// <summary>A table that scrolls sideways when the window is narrower than <paramref name="minWidth"/>, instead of cutting off its last columns.</summary>
    public static Control Scrollable(Control table, double minWidth)
    {
        table.MinWidth = minWidth;
        var sv = new ScrollViewer
        {
            HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
            Content = table
        };
        // A scroll viewer measures its content with no width limit, so star columns would take their content's width and the last columns run off the card:
        // the table is as wide as the viewer (or its minimum, then it scrolls)
        sv.SizeChanged += (_, e) => table.Width = Math.Max(minWidth, e.NewSize.Width);
        return sv;
    }

    private static ColumnDefinitions Defs(Col[] cols)
    {
        var d = new ColumnDefinitions();
        for (var i = 0; i < cols.Length; i++)
        {
            var w = cols[i].Width;
            d.Add(new ColumnDefinition(double.TryParse(w, System.Globalization.CultureInfo.InvariantCulture, out var px) ? new GridLength(Size(px)) : GridLength.Parse(w)) { MinWidth = Size(cols[i].Min) });
        }

        return d;
    }

    /// <summary>The column headers.</summary>
    private static Grid Header(Col[] cols)
    {
        var head = new Grid
        {
            ColumnDefinitions = Defs(cols),
            ColumnSpacing = Space.L,
            Margin = new Thickness(Space.L, 0, Space.L, Space.S)
        };
        for (var c = 0; c < cols.Length; c++)
        {
            var text = Txt(cols[c].Head, TextSize.TableHeader, true, Muted).With(t =>
            {
                t.VerticalAlignment = VerticalAlignment.Center;
                t.TextWrapping = Avalonia.Media.TextWrapping.NoWrap;
                t.TextTrimming = Avalonia.Media.TextTrimming.CharacterEllipsis;   // one line; a squeezed column shows "Pa…", not a letter per line
                // the full name only where the column cuts it off: a tooltip that repeats what you can read says nothing
                var full = cols[c].Head;
                t.SizeChanged += (_, _) => ToolTip.SetTip(t, t.TextLayout.TextLines.Any(l => l.HasCollapsed) ? full : null);
            });
            Control cell = text;
            if (cols[c].HelpOpen is { } open)
            {
                var info = IconBtn("info", "What do the values mean?", open);
                info.Padding = new Thickness(Space.XS);
                cell = new StackPanel { Orientation = Orientation.Horizontal, Spacing = Space.XXS, Children = { text, info } };
            }
            else if (cols[c].Help is { } help)
            {
                // the header text, then a small ⓘ that opens the explanation of the column's values
                var info = IconBtn("info", "What do the values mean?", () => { });
                info.Padding = new Thickness(Space.XS);
                info.Flyout = InfoFlyout.Make(help(), PlacementMode.BottomEdgeAlignedLeft);
                cell = new StackPanel { Orientation = Orientation.Horizontal, Spacing = Space.XXS, Children = { text, info } };
            }

            Grid.SetColumn(cell, c);
            if (cols[c].Right)
            {
                cell.HorizontalAlignment = HorizontalAlignment.Right;
            }

            head.Children.Add(cell);
        }

        return head;
    }

    /// <summary>One row: its cells in the columns, a divider above, hover, selection and click.</summary>
    private static Border RowOf(Col[] cols, TableRow r)
    {
        var g = new Grid
        {
            ColumnDefinitions = Defs(cols),
            ColumnSpacing = Space.L
        };
        for (var c = 0; c < r.Cells.Length; c++)
        {
            r.Cells[c].VerticalAlignment = VerticalAlignment.Center;
            if (c < cols.Length && cols[c].Right)
            {
                // a Grid cell lays out its own left and right buttons: it fills the column
                r.Cells[c].HorizontalAlignment = r.Cells[c] is Grid ? HorizontalAlignment.Stretch : HorizontalAlignment.Right;
            }

            if (c < cols.Length && Cols.IsButtons(cols[c]) && r.Cells[c] is StackPanel buttons)
            {
                buttons.Spacing = 0;
            }

            if (c < cols.Length && cols[c].Width.EndsWith('*'))
            {
                r.Cells[c].ClipToBounds = true;   // a column squeezed by the others' minimums hides its text instead of drawing over them
            }

            Grid.SetColumn(r.Cells[c], c);
            g.Children.Add(r.Cells[c]);
        }
        // Straight divider on the outer border; only the inner highlight is rounded.
        var row = new Border
        {
            Padding = new Thickness(Space.L, Space.M),
            CornerRadius = new CornerRadius(Radius.M),
            Child = g,
            Background = Avalonia.Media.Brushes.Transparent
        };
        var divider = new Border
        {
            BorderThickness = new Thickness(0, Space.Hair, 0, 0),
            Padding = new Thickness(0, Space.XXS),
            Child = row
        }.Themed(Border.BorderBrushProperty, BorderKey);
        if (r.Selected)
        {
            row.Themed(Border.BackgroundProperty, Selected);
            divider.Classes.Add(SelectedClass);   // a page can scroll to the selected row
        }

        if (r.Click is { } click)
        {
            row.Cursor = Hand;
            if (!r.Selected)
            {
                row.Hover();
            }
            row.PointerReleased += (_, e) => { if (e.InitialPressMouseButton == Avalonia.Input.MouseButton.Left) { click(); } };
            row.Keys(click);
        }

        if (r.Menu is { } menu)
        {
            row.ContextRequested += (_, e) =>
            {
                menu().Open(row);   // made when asked: it shows the tags as they are now
                e.Handled = true;
            };
        }

        if (r.Enter)
        {
            Motion.Enter(divider, Duration.Fast, -Space.XS);
        }

        return divider;
    }

    /// <summary>
    /// A long table whose rows are built only for the part on screen (<see cref="VirtualRows"/>): <paramref name="rows"/> make a row when it comes near, so hundreds of rows cost
    /// a screenful of controls. Needs the page's scroll viewer above it; the header stays with the table, not with the screen.
    /// </summary>
    public static Control Virtual(Col[] cols, IReadOnlyList<Func<TableRow>> rows, string empty = "Nothing found.")
    {
        if (rows.Count <= VirtualFrom)
        {
            return Build(cols, rows.Select(m => m()), empty);   // a short list: every row at once, nothing to manage
        }

        var sp = new StackPanel();
        sp.Children.Add(Header(cols));
        sp.Children.Add(rows.Count == 0
            ? Txt(empty, TextSize.Body, false, Muted).With(t => t.Margin = new Thickness(Space.L, Space.M))
            : new VirtualRows(rows.Count, i => RowOf(cols, rows[i]())));
        return sp;
    }
}
