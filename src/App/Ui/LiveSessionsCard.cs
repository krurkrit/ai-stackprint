// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>"Running sessions" on Usage › app: the context fill of each session active lately (<see cref="LiveSessions"/>); a row opens its log.</summary>
internal static class LiveSessionsCard
{
    public static Control Build(Ctx x, AppDefinition d)
    {
        var host = new ContentControl();
        var projects = x.S.Projects.ToList();
        Busy.Into(host, "Reading running sessions…", _ => LiveSessions.Find(LogReader.Find(d, projects, usage: true), DateTime.Now), found => found.Count == 0
            ? new Panel().With(_ => host.IsVisible = false)   // nothing running: no card, and no gap
            : Section("chat_multiple", "Running sessions", Table.Build(
                [new Col("Project", "2*"), new Col("Model", "2*"), new Col("Context", "2*"), new Col("Last reply", "1*", true)],
                found.Select(s => new TableRow(
                [
                    Txt(s.Project.Length > 0 ? s.Project : "–", TextSize.Body, true), Txt(s.Model, TextSize.TableCell), Fill(s),
                    Txt(s.Modified.ToString("t"), TextSize.TableCell)
                ], () => x.OpenSession(d.Id, s.Path))))));
        return host;
    }

    private static TextBlock Fill(LiveSession s) => s.Percent is { } p
        ? Txt($"{p:0}% of {UsageCard.Fmt(s.Window!.Value)}{(p >= LiveSession.WarnAt ? " · compacts soon" : "")}", TextSize.Description, false, p >= LiveSession.WarnAt ? WarningKey : W.Text)
        : Txt($"{UsageCard.Fmt(s.Used)} tokens", TextSize.Description);
}
