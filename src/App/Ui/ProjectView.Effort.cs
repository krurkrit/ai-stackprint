// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Avalonia.Controls;

namespace AiStackprint.Ui;

/// <summary>Overview's Effort card (<see cref="EffortCard"/>): the levels the project's sessions of the last 30 days ran at. No card when no log says one.</summary>
internal partial class ProjectView
{
    private readonly HashSet<string> _effortOff = [];   // models the card's menu leaves out

    private ContentControl Efforts(string project, IReadOnlySet<string> chosen)
    {
        var use = Use(project, chosen);
        var host = new ContentControl();
        Busy.Into(host, T.Get("project.readingLogs"), _ => Last(use.Value, UsageDays).Buckets.ToList(), buckets =>
        {
            var card = EffortCard.Build(T.Get("project.effort", ("count", UsageDays)), buckets, UsageDays, _effortOff);
            host.IsVisible = card != null;   // no card, and no gap
            return card ?? (Control)new Panel();
        });
        return host;
    }
}
