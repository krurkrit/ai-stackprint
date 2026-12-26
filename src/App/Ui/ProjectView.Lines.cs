// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// Overview's Lines changed card: what the agent added and removed in code files in this project over the last 30 days, a bar per day and the most
/// changed files. The edits come with the project's sessions (<see cref="ProjectUse"/>), so the card counts the same sessions as Usage beside it.
/// </summary>
internal partial class ProjectView
{
    private const int LinesDays = 30;

    private Control Lines(string project, IReadOnlySet<string> chosen)
    {
        var host = new ContentControl();
        var use = Use(project, chosen);
        Busy.Into(host, T.Get("project.readingLogs"), _ => Last(use.Value, LinesDays), LinesBody);
        return Section("code", T.Get("project.lines.title", ("count", LinesDays)), host);
    }

    private static Control LinesBody(ProjectUse use)
    {
        var edits = LinesChanged.Of(use.Edits, new HashSet<string> { LineCount.Code });
        if (edits.Count == 0)
        {
            return Txt(T.Get("project.lines.none"), TextSize.Description, false, Muted);
        }

        var total = LinesChanged.Sum(edits);
        var cost = AppUsage.CostOf(use.Buckets);
        var today = DateOnly.FromDateTime(DateTime.Today);
        var bars = LinesChanged.ByDay(edits, today.AddDays(1 - LinesDays), today)
            .Select(d => (d.Day, new double[] { d.Added, d.Removed }, $"{d.Day:yyyy-MM-dd}\n+{d.Added:N0} −{d.Removed:N0}")).ToList();
        var parts = new List<Control> { LinesCard.Plus(total.Added), LinesCard.Minus(total.Removed), Txt(T.Get("common.files", ("count", total.Files)), TextSize.Description) };
        if (LinesChanged.PerHundredAdded(cost, total.Added) is { } per)
        {
            parts.Add(Txt(T.Get("project.lines.per", ("cost", UsageCard.Money(per))), TextSize.Description, false, Muted));
        }

        var line = Row([.. parts]);

        var files = LinesChanged.ByFile(edits).Take(5).Select(f => new TableRow([Mono(Path.GetFileName(f.File)), LinesCard.Plus(f.Total.Added), LinesCard.Minus(f.Total.Removed)])).ToList();
        return new StackPanel
        {
            Spacing = Space.L,
            Children =
            {
                line,
                DayBars.Build(bars, [SuccessMark, ErrorMark]),
                Txt(T.Get("project.lines.note"), TextSize.Description, false, Muted),
                Table.Build([new Col(T.Get("project.lines.most"), "4*", Min: 140), new Col(T.Get("lines.added"), "*", true), new Col(T.Get("lines.removed"), "*", true)], files)
            }
        };
    }
}
