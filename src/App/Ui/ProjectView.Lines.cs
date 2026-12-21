// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// Overview's Lines changed card: what the agent added and removed in code files in this project over the last 30 days, a bar per day and the most
/// changed files. The edits come with the usage of the project's apps; a project is found by its folder name, as the logs name it.
/// </summary>
internal partial class ProjectView
{
    private const int LinesDays = 30;

    private Control Lines(string project, IReadOnlySet<string> chosen)
    {
        var host = new ContentControl();
        var defs = chosen.Select(x.S.Def).OfType<AppDefinition>().Where(UsageStats.Supports).ToList();
        var projects = x.S.Projects.ToList();
        var name = Ctx.ProjectName(project);
        var archive = x.Archive;
        Busy.Into(host, "Reading its logs…", ct => UsageReport.Compute(defs, projects, DateTime.Today.AddDays(1 - LinesDays), ct, archive),
            usage => LinesBody(usage, name));
        return Section("code", $"Lines changed · {LinesDays} days", host);
    }

    private static Control LinesBody(List<AppUsage> usage, string name)
    {
        var edits = LinesChanged.Of(usage.SelectMany(a => a.Result.Edits ?? []).Where(e => string.Equals(e.Project, name, StringComparison.OrdinalIgnoreCase)),
            new HashSet<string> { LineCount.Code });
        if (edits.Count == 0)
        {
            return Txt("No code edits by an agent in this project in the last 30 days.", TextSize.Description, false, Muted);
        }

        var total = LinesChanged.Sum(edits);
        var cost = AppUsage.CostOf(usage.SelectMany(a => a.Result.Buckets).Where(b => string.Equals(b.Project, name, StringComparison.OrdinalIgnoreCase)));
        var today = DateOnly.FromDateTime(DateTime.Today);
        var bars = LinesChanged.ByDay(edits, today.AddDays(1 - LinesDays), today)
            .Select(d => (d.Day, new double[] { d.Added, d.Removed }, $"{d.Day:yyyy-MM-dd}\n+{d.Added:N0} −{d.Removed:N0}")).ToList();
        var parts = new List<Control> { LinesCard.Plus(total.Added), LinesCard.Minus(total.Removed), Txt($"{total.Files:N0} files", TextSize.Description) };
        if (LinesChanged.PerHundredAdded(cost, total.Added) is { } per)
        {
            parts.Add(Txt($"{UsageCard.Money(per)} per 100 lines added", TextSize.Description, false, Muted));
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
                Txt("Code files only: lines the agent added and removed by its successful edits. Usage › Lines changed has the other kinds.", TextSize.Description, false, Muted),
                Table.Build([new Col("Most changed files", "4*", Min: 140), new Col("Added", "*", true), new Col("Removed", "*", true)], files)
            }
        };
    }
}
