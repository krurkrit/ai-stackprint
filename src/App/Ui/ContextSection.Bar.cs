// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// The size bar of an app's launch files: one segment per file in load order (chart colors, the same as the dot before its number in the table), the part past
/// the limit in the danger color after a mark at the limit; under it the share in the status color from 80 % (<see cref="ContextUse.Of"/>).
/// </summary>
internal partial class ContextSection
{
    /// <summary>Status text for a share of a limit: muted below 80 %, warning from it, error over the limit (<see cref="ContextUse.Of"/>).</summary>
    internal static string LevelText(ContextLevel level) => level switch { ContextLevel.Over => ErrorKey, ContextLevel.Near => WarningKey, _ => Muted };

    /// <summary>The launch files that count toward the limit, in load order: the ones the bar and the table's order column number from 1.</summary>
    private static List<ContextFile> Counted(ContextReport r) => [.. r.Files.Where(f => f.Counted && f.Load is LoadWhen.Always or LoadWhen.Imported)];

    private StackPanel Bar(ContextReport r, long limit)
    {
        var used = r.Wanted;
        var level = ContextUse.Of(used, limit);
        var bar = new Grid { Height = Sizes.BarThin, ClipToBounds = true };
        long at = 0;
        var n = 0;
        var keys = SizeKeys(r);
        void Segment(long size, string brush, string tip)
        {
            if (size <= 0)
            {
                return;
            }

            bar.ColumnDefinitions.Add(new ColumnDefinition(size, GridUnitType.Star));
            var b = new Border().Themed(Border.BackgroundProperty, brush);
            ToolTip.SetTip(b, tip);
            Grid.SetColumn(b, bar.ColumnDefinitions.Count - 1);
            bar.Children.Add(b);
        }

        foreach (var f in Counted(r))
        {
            n++;
            var size = r.Wants(f);
            var inside = Math.Clamp(limit - at, 0, size);
            var name = T.Get("context.file", ("number", n), ("file", ShortPath(f.Path)), ("size", size), ("unit", ItemNames.Unit(r.Unit)));
            Segment(inside, keys[n - 1], name);
            Segment(size - inside, ErrorMark, f.Cut ? T.Get("context.file.cut", ("file", name), ("size", size - inside)) : T.Get("context.file.past", ("file", name), ("size", size - inside)));
            at += size;
        }

        Segment(limit - at, Subtle, T.Get("context.left", ("size", Math.Max(0, limit - at)), ("unit", r.Unit)));
        var track = new Border { CornerRadius = new CornerRadius(Radius.S), ClipToBounds = true, Child = bar };
        var pct = limit == 0 ? 0 : 100.0 * used / limit;
        var caption = Txt((level == ContextLevel.Over ? T.Get("context.bar.over", ("used", used), ("limit", limit), ("unit", ItemNames.Unit(r.Unit)), ("percent", pct.ToString("0"))) : T.Get("context.bar", ("used", used), ("limit", limit), ("unit", ItemNames.Unit(r.Unit)), ("percent", pct.ToString("0")))) + " " + r.LimitNote,
            TextSize.Description, false, LevelText(level)).With(t => t.TextWrapping = Avalonia.Media.TextWrapping.Wrap);
        Control shown = track;
        if (used > limit)
        {
            var mark = new Grid { ColumnDefinitions = new ColumnDefinitions($"{limit}*,{used - limit}*"), Children = { track } };
            Grid.SetColumnSpan(track, 2);
            var line = new Border { Width = Stroke.Medium, Margin = new Thickness(0, -Space.XS, 0, -Space.XS), HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left }
                .Themed(Border.BackgroundProperty, Text);
            ToolTip.SetTip(line, T.Get("context.limit", ("limit", limit), ("unit", r.Unit)));
            Grid.SetColumn(line, 1);
            mark.Children.Add(line);
            shown = mark;
        }

        return new StackPanel { Spacing = Space.XS, Children = { shown, caption } };
    }

    /// <summary>The color of each counted file, in load order: the largest takes chart color 1, the next 2, and so on.</summary>
    private static string[] SizeKeys(ContextReport r) => RankKeys([.. Counted(r).Select(f => (double)r.Wants(f))]);

    /// <summary>The order number of a launch file and the dot of its bar segment; "–" for a file that does not count toward the limit.</summary>
    private static Control Order(ContextReport r, ContextFile f)
    {
        var n = Counted(r).IndexOf(f) + 1;
        if (n == 0)
        {
            return Txt("–", TextSize.Description, false, Muted).With(t => ToolTip.SetTip(t, f.Load is LoadWhen.Always or LoadWhen.Imported ? T.Get("context.notCounted") : T.Get("context.notAtLaunch")));
        }

        return Row(new Border { Width = Sizes.Dot, Height = Sizes.Dot, CornerRadius = new CornerRadius(Radius.XS), VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center }
            .Themed(Border.BackgroundProperty, r.Limit == null ? Muted : SizeKeys(r)[n - 1]), Txt($"{n}", TextSize.Description));
    }
}
