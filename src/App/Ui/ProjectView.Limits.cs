// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;
using Avalonia.Layout;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// Overview's Instructions card: one line per app with a documented limit, how full the files make it when a session starts in the project folder (from
/// the projects' checks, <see cref="Models.AppState.ContextUses"/>), in the status color from 80 %; the files themselves are on the Instructions tab.
/// </summary>
internal partial class ProjectView
{
    private Control Limits(string project, IReadOnlySet<string> chosen)
    {
        var open = Btn("Open Instructions", () => OpenTab("Instructions"), false, "document");
        var lines = new StackPanel { Spacing = Space.S };
        if (!x.S.HealthReady || !x.S.ContextProjects.Contains(project))
        {
            lines.Children.Add(Busy.Status("Checking projects…", out _));
            return Section("brain_circuit", "Instructions", lines, open);
        }

        var uses = x.S.ContextUses.Where(u => ContextBudget.Same(u.Project, project) && ContextBudget.Same(u.Start, project) && chosen.Contains(u.AppId))
            .OrderByDescending(u => u.Percent).ToList();
        foreach (var u in uses)
        {
            var level = u.Level;
            var icon = Dot(level switch { ContextLevel.Over => ErrorMark, ContextLevel.Near => WarningMark, _ => SuccessMark });
            var text = $"{x.AppName(u.AppId)}: {u.Used:N0} of {u.Limit:N0} {u.Unit} ({u.Percent:0}%)" + (level == ContextLevel.Over ? ", over the limit" : "");
            lines.Children.Add(Row(icon, Txt(text, TextSize.Description, false, level == ContextLevel.Fine ? Text : ContextSection.LevelText(level))).With(r => r.VerticalAlignment = VerticalAlignment.Center));
        }

        if (uses.Count == 0)
        {
            lines.Children.Add(Txt("No instruction file here counts against a known size limit.", TextSize.Description, false, Muted));
        }

        return Section("brain_circuit", "Instructions", lines, open);
    }

    /// <summary>Shows tab <paramref name="name"/> (a name in <see cref="Build"/>), remembered like a click on it.</summary>
    private void OpenTab(string name)
    {
        x.S.State.ProjectTab = name;
        StateStore.Save(x.S.State);
        x.Refresh();
    }
}
