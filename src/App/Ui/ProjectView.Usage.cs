// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// Overview's Usage card: cost, tokens, sessions, time in use and active days of the last 30 days, a bar per day by model and a line per model. The
/// project's sessions are read once per visit (<see cref="Use"/>) for every card that needs them.
/// </summary>
internal partial class ProjectView
{
    private const int MostDays = 90, UsageDays = 30, ModelsShown = 5;

    private (string Project, string Apps, object Scan, Lazy<ProjectUse> Use)? _use;

    /// <summary>The project's use of the last 90 days by its apps, read when first asked for (on a worker) and shared by the page's cards and tabs until it is left or scanned again.</summary>
    private Lazy<ProjectUse> Use(string project, IReadOnlySet<string> chosen)
    {
        var apps = string.Join('|', chosen.Order(StringComparer.Ordinal));
        if (_use is { } had && had.Project == project && had.Apps == apps && ReferenceEquals(had.Scan, x.S.Items))
        {
            return had.Use;
        }

        var defs = LimitAccounts.With([.. chosen.Select(x.S.Def).OfType<AppDefinition>()], x.S.Settings);
        var projects = x.S.Projects.Append(project).Distinct().ToList();
        var archive = x.Archive;
        var use = new Lazy<ProjectUse>(() => ProjectUse.Of(project, defs, projects, DateTime.Today.AddDays(1 - MostDays), CancellationToken.None, archive));
        _use = (project, apps, x.S.Items, use);
        return use;
    }

    private static ProjectUse Last(ProjectUse use, int days) => use.Since(DateOnly.FromDateTime(DateTime.Today).AddDays(1 - days));

    /// <summary>Usage beside Git, the same height.</summary>
    private Grid UsageAndGit(string project, IReadOnlySet<string> chosen)
    {
        var host = new ContentControl();
        var use = Use(project, chosen);
        Busy.Into(host, "Reading its logs…", _ => Last(use.Value, UsageDays), UsageBody);
        var row = new Grid { ColumnDefinitions = new ColumnDefinitions("5*,3*"), ColumnSpacing = Space.XL };
        var git = Git(project);
        Grid.SetColumn(git, 1);
        row.Children.Add(Section("data_pie", $"Usage · {UsageDays} days", host));
        row.Children.Add(git);
        return row;
    }

    private static Control UsageBody(ProjectUse use)
    {
        var all = use.Buckets.ToList();
        if (all.Count == 0)
        {
            return Txt($"No use of its apps in this project in the last {UsageDays} days. Apps that keep session logs (Claude Code, Codex and others) show up here.", TextSize.Description, false, Muted);
        }

        var tiles = new WrapPanel();
        void Tile(string label, string value) => tiles.Children.Add(UsageCard.Stat(label, value).With(s => s.Margin = new Thickness(0, 0, Space.M, Space.M)));
        if (AppUsage.CostOf(all) is { } cost)
        {
            Tile("Est. cost", UsageCard.Money(cost));
        }

        Tile("Tokens", UsageCard.Fmt(ProjectUse.TokensOf(all)));
        if (use.Sessions.Count > 0)
        {
            Tile("Sessions", use.Sessions.Count.ToString("N0"));
            Tile("Time in use", UsageView.Minutes(use.Sessions.Sum(s => s.Minutes)));
        }

        Tile("Active days", $"{all.Select(b => b.Day).Distinct().Count()} of {UsageDays}");

        var models = all.GroupBy(b => b.Model).Select(g => (Name: g.Key, Tokens: ProjectUse.TokensOf(g), Cost: AppUsage.CostOf(g))).OrderByDescending(m => m.Tokens).ToList();
        var own = models.Take(ModelsShown).ToList();
        if (models.Count > ModelsShown)
        {
            var rest = models.Skip(ModelsShown).ToList();
            own.Add(("Other", rest.Sum(m => m.Tokens), rest.Exists(m => m.Cost != null) ? rest.Sum(m => m.Cost ?? 0) : null));
        }

        var legend = new WrapPanel { ItemSpacing = Space.XL, LineSpacing = Space.XS };
        string[] keys = [.. own.Select((_, i) => i < ModelsShown ? ChartKey(i + 1) : Muted)];
        for (var i = 0; i < own.Count; i++)
        {
            legend.Children.Add(DotText($"{own[i].Name}  {UsageCard.Fmt(own[i].Tokens)}{(own[i].Cost is { } c ? " · " + UsageCard.Money(c) : "")}", keys[i]));
        }

        var body = new StackPanel { Spacing = Space.L, Children = { tiles, DayBars.Build(Bars(all, [.. own.Take(ModelsShown).Select(m => m.Name)], keys.Length), keys, archived: use.Kept), legend } };
        if (use.Kept.Count > 0)
        {
            body.Children.Add(Txt(DayBars.KeptNote, TextSize.Description, false, Muted));
        }

        return body;
    }

    private static List<(DateOnly Day, double[] Parts, string Tip)> Bars(List<UsageBucket> all, List<string> models, int parts)
    {
        var byDay = all.ToLookup(b => b.Day);
        var today = DateOnly.FromDateTime(DateTime.Today);
        var bars = new List<(DateOnly, double[], string)>();
        for (var d = today.AddDays(1 - UsageDays); d <= today; d = d.AddDays(1))
        {
            var values = new double[parts];
            foreach (var b in byDay[d])
            {
                values[models.IndexOf(b.Model) is >= 0 and var i ? i : parts - 1] += b.Input + b.Output + b.CacheWrite;
            }

            var tokens = ProjectUse.TokensOf(byDay[d]);
            bars.Add((d, values, $"{d:yyyy-MM-dd}\n" + (tokens == 0 ? "No usage" : $"{UsageCard.Fmt(tokens)} tokens{(AppUsage.CostOf(byDay[d]) is { } c ? " · " + UsageCard.Money(c) : "")}")));
        }

        return bars;
    }
}
