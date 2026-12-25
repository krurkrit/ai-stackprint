// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>The Memory tab's second card: the plans Claude Code wrote in this project's sessions (<see cref="ClaudePlans"/>), each with the session it came from. No card when there are none.</summary>
internal partial class ProjectView
{
    private string? _plan;   // the plan shown, by path

    private Control Plans(string project, IReadOnlySet<string> chosen)
    {
        var folder = ClaudePlans.Folder(PathUtil.Home);
        if (!ClaudePlans.Any(folder))
        {
            return new Panel { IsVisible = false };   // no gap either
        }

        var use = Use(project, chosen);
        var host = new ContentControl();
        Busy.Into(host, "Looking for plans…", ct =>
        {
            var names = new SessionNames();
            var sessions = use.Value.Sessions.Where(s => s.App == ClaudeCode).OrderBy(s => s.Start).ToList();
            return ClaudePlans.Read(folder, sessions.Select(s => s.Path), ct)
                .ConvertAll(p => (Plan: p, Session: Named(sessions.First(s => s.Path == p.Session), names.Of(p.Session))));
        }, plans =>
        {
            host.IsVisible = plans.Count > 0;
            return plans.Count > 0 ? PlansCard(folder, plans) : new Panel();
        });
        return host;
    }

    private Border PlansCard(string folder, List<(ClaudePlan Plan, string Session)> plans)
    {
        var list = PreviewList.Build([.. plans.Select(p => new PreviewList.Entry(p.Plan.Path, p.Plan.Title, "", () => From(p.Plan, p.Session), p.Plan.Modified))], _plan, path => _plan = path);
        return Section("text_bullet_list", $"Plans · {plans.Count:N0}", new StackPanel
        {
            Spacing = Space.L,
            Children = { list, Txt($"Files in {KeysTable.Short(folder)}, matched by the plan name each session log of the last {MostDays} days holds. A plan no session names is not shown.", TextSize.Description, false, Muted) }
        });
    }

    private WrapPanel From(ClaudePlan plan, string session)
    {
        var link = Txt(session, TextSize.Description, false, Link);
        link.Cursor = Hand;
        link.Background = Avalonia.Media.Brushes.Transparent;   // a click between the letters counts too
        link.PointerReleased += (_, e) =>
        {
            if (e.InitialPressMouseButton != Avalonia.Input.MouseButton.Left)
            {
                return;   // a right-click opens the Copy menu
            }

            e.Handled = true;   // not also a click on the row
            x.OpenSession(ClaudeCode, plan.Session);
        };
        link.Keys(() => x.OpenSession(ClaudeCode, plan.Session));
        return new() { ItemSpacing = Space.XS, Children = { Txt("from session", TextSize.Description, false, Muted), link } };
    }
}
