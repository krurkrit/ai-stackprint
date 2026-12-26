// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;

using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>"Where it went" on the Usage page: cost per project per day as a heatmap; a cell lists that day's sessions in that project, and a row opens one in the log viewer.</summary>
internal partial class UsageView
{
    private const int HeatRows = 7, HeatSteps = 4;
    private const double CellHeight = 18, EmptyOpacity = 0.35, StepOpacity = 0.22, LabelMax = 160;

    private (string Name, DateOnly Day)? _cell;

    private Border Where(List<AppUsage> apps)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var first = today.AddDays(1 - _days);
        var map = UsageMap.Build(apps.SelectMany(a => a.Result.Buckets), first, today, HeatRows);
        Control body = map.Rows.Count == 0
            ? Txt(T.Get("usage.noCost"), TextSize.Description, false, Muted)
            : new StackPanel { Spacing = Space.L, Children = { HeatGrid(map, first), HeatLegend(map), Sessions(apps, map) } };
        return Section("data_pie", T.Get("usage.where"), body);
    }

    /// <summary>The step's opacity: the darkest step is fully opaque.</summary>
    private static double StepOf(int level) => 1 - ((HeatSteps - level) * StepOpacity);

    /// <summary>The row's name as shown: a project's folder, No project, or Other for the projects without a row of their own.</summary>
    private static string NameOf(HeatRow row) => row.Project == null ? T.Get("usage.heat.other") : string.IsNullOrWhiteSpace(row.Project) ? T.Get("filter.noProject") : row.Name;

    private Grid HeatGrid(HeatMap map, DateOnly first)
    {
        var days = map.Rows[0].Values.Length;
        var grid = new Grid { RowSpacing = Space.XXS, ColumnSpacing = Space.XXS };
        grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        for (var d = 0; d < days; d++)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition(CellHeight, GridUnitType.Pixel));
        }

        for (var r = 0; r < map.Rows.Count; r++)
        {
            var row = map.Rows[r];
            grid.RowDefinitions.Add(new RowDefinition(CellHeight, GridUnitType.Pixel));
            var name = Txt(NameOf(row), TextSize.Description, false, Muted).With(t =>
            {
                t.MaxWidth = LabelMax;
                t.TextTrimming = Avalonia.Media.TextTrimming.CharacterEllipsis;
                t.VerticalAlignment = VerticalAlignment.Center;
                t.Margin = new Thickness(0, 0, Space.M, 0);
                if (row.Project != null)
                {
                    ToolTip.SetTip(t, row.Project);
                }
            });
            Grid.SetRow(name, r);
            grid.Children.Add(name);
            for (var d = 0; d < days; d++)
            {
                var cell = Cell(map, row, d, first.AddDays(d));
                Grid.SetRow(cell, r);
                Grid.SetColumn(cell, d + 1);
                grid.Children.Add(cell);
            }
        }

        // A label every few days, like the day bars
        grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        var step = Math.Max(1, (int)Math.Ceiling(days / 8.0));
        for (var d = 0; d < days; d += step)
        {
            var day = first.AddDays(d);
            var label = Txt(day.Day == 1 ? T.Date(day.ToDateTime(TimeOnly.MinValue), "date.month") : day.Day.ToString(CultureInfo.CurrentCulture), TextSize.ChartLabel, false, Muted).With(t =>
            {
                t.TextWrapping = Avalonia.Media.TextWrapping.NoWrap;
                t.HorizontalAlignment = HorizontalAlignment.Left;
                t.Margin = new Thickness(0, Space.XS, 0, 0);
            });
            Grid.SetRow(label, map.Rows.Count);
            Grid.SetColumn(label, d + 1);
            Grid.SetColumnSpan(label, Math.Min(step, days - d));
            grid.Children.Add(label);
        }

        // Square cells that fit: smaller than their full size when the period's days do not (90 days)
        grid.SizeChanged += (_, e) =>
        {
            var room = e.NewSize.Width - grid.ColumnDefinitions[0].ActualWidth;
            var side = Math.Clamp((room / days) - grid.ColumnSpacing, 1, CellHeight);
            foreach (var column in grid.ColumnDefinitions.Skip(1))
            {
                column.Width = new GridLength(side);
            }

            foreach (var line in grid.RowDefinitions.Take(map.Rows.Count))
            {
                line.Height = new GridLength(side);
            }
        };
        return grid;
    }

    private Border Cell(HeatMap map, HeatRow row, int d, DateOnly day)
    {
        var v = row.Values[d];
        var level = map.Level(v, HeatSteps);
        var selected = _cell is { } c && c.Name == row.Name && c.Day == day;
        var cell = new Border
        {
            CornerRadius = new CornerRadius(Radius.XS),
            Opacity = level == 0 ? EmptyOpacity : StepOf(level),
            BorderThickness = new Thickness(selected ? Stroke.Medium : 0),
            Cursor = v > 0 ? Hand : null
        };
        cell.Themed(Border.BackgroundProperty, level == 0 ? BorderKey : ChartKey(1));
        if (selected)
        {
            cell.Themed(Border.BorderBrushProperty, Text);
        }

        var shown = v > 0 ? (map.Money ? UsageCard.Money((decimal)v) : T.Get("common.tokens", ("tokens", UsageCard.Fmt((long)v)))) : T.Get("usage.noUse");
        ToolTip.SetTip(cell, T.Get("usage.heat.tokensIn", ("project", NameOf(row)), ("date", T.Date(day.ToDateTime(TimeOnly.MinValue), "date.weekday")), ("value", shown)));
        Avalonia.Automation.AutomationProperties.SetName(cell, $"{NameOf(row)}, {day:yyyy-MM-dd}: {shown}");
        if (v > 0)
        {
            cell.PointerReleased += (_, e) =>
            {
                if (e.InitialPressMouseButton == Avalonia.Input.MouseButton.Left)
                {
                    _cell = _cell is { } on && on.Name == row.Name && on.Day == day ? null : (row.Name, day);   // a second click closes the list
                    x.Refresh();
                }
            };
        }

        return cell;
    }

    private static Control HeatLegend(HeatMap map)
    {
        var sw = new StackPanel { Orientation = Orientation.Horizontal, Spacing = Space.XXS, VerticalAlignment = VerticalAlignment.Center };
        for (var l = 1; l <= HeatSteps; l++)
        {
            sw.Children.Add(new Border { Width = CellHeight, Height = CellHeight / 2, CornerRadius = new CornerRadius(Radius.XS), Opacity = StepOf(l) }.Themed(Border.BackgroundProperty, ChartKey(1)));
        }

        var max = map.Money ? UsageCard.Money((decimal)map.Max) : T.Get("common.tokens", ("tokens", UsageCard.Fmt((long)map.Max)));
        var what = map.Money ? T.Get("usage.heat.cost") : T.Get("usage.heat.tokens");
        return Row(Txt(T.Get("usage.heat.less"), TextSize.Description, false, Muted), sw, Txt(T.Get("usage.heat.more", ("max", max)), TextSize.Description, false, Muted), Txt(what, TextSize.Description, false, Muted));
    }

    /// <summary>The sessions of the clicked cell: when, which app, how long, tokens; a row opens the session in the log viewer.</summary>
    private Control Sessions(List<AppUsage> apps, HeatMap map)
    {
        if (_cell is not { } c || map.Rows.FirstOrDefault(r => r.Name == c.Name) is not { } row)
        {
            return new Panel();
        }

        var shown = map.Rows.Where(r => r.Project != null).Select(r => r.Project!).ToHashSet();
        var list = apps.SelectMany(a => UsageMap.SessionsOn(a.Result.Spans ?? [], c.Day, row.Project, shown).Select(s => (a.App, Session: s))).OrderBy(p => p.Session.Start).ToList();
        var title = Txt(NameOf(row) + " · " + T.Date(c.Day.ToDateTime(TimeOnly.MinValue), "date.weekdayLong"), TextSize.Body, true);
        if (list.Count == 0)
        {
            return new StackPanel { Spacing = Space.M, Children = { title, Txt(T.Get("usage.heat.noSessions"), TextSize.Description, false, Muted) } };
        }

        var names = new SessionNames();
        var called = list.Select(p => names.Of(p.Session.Path)).ToList();
        var named = called.Any(n => n != null);   // the Session column only when an app has named one of them
        var rows = list.Select((p, i) =>
        {
            List<Control> cells =
            [
                Txt(p.Session.Start.ToString("t", CultureInfo.CurrentCulture), TextSize.TableCell), AppName(p.App.Logo, p.App.Category, p.App.Name, Sizes.LogoS),
                Txt(Minutes(p.Session.Minutes), TextSize.TableCell), Txt(UsageCard.Fmt(p.Session.Tokens), TextSize.TableCell)
            ];
            if (named)
            {
                cells.Insert(1, Txt(called[i] ?? "–", TextSize.TableCell));
            }

            return new TableRow([.. cells], p.Session.Path == "" ? null : () => x.OpenSession(p.App.Id, p.Session.Path));   // a day kept by the archive has no file to open
        });
        return new StackPanel
        {
            Spacing = Space.M,
            Children = { title, Table.Build(named
                ? [new Col(T.Get("usage.started"), "1*"), new Col(T.Get("usage.session"), "3*"), new Col(T.Get("column.app"), "2*"), new Col(T.Get("usage.inUse"), "1*", true), new Col(T.Get("usage.tokens"), "1*", true)]
                : [new Col(T.Get("usage.started"), "1*"), new Col(T.Get("column.app"), "2*"), new Col(T.Get("usage.inUse"), "1*", true), new Col(T.Get("usage.tokens"), "1*", true)], rows) }
        };
    }

    /// <summary>"42 min", "1 h 20 min", "under a minute".</summary>
    internal static string Minutes(double minutes) => minutes < 1 ? T.Get("time.underMinute")
        : minutes < 60 ? T.Get("time.minutes", ("minutes", minutes.ToString("0"))) : T.Get("time.hoursMinutes", ("hours", (int)(minutes / 60)), ("minutes", ((int)(minutes % 60)).ToString("00")));
}
