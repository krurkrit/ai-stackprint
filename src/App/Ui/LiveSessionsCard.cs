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
        Busy.Into(host, T.Get("sessions.reading"), _ =>
        {
            var names = new SessionNames();
            return LiveSessions.Find(LogReader.Find(d, projects, usage: true), DateTime.Now).Select(s => (Session: s, Name: names.Of(s.Path))).ToList();
        }, found => found.Count == 0
            ? new Panel().With(_ => host.IsVisible = false)   // nothing running: no card, and no gap
            : Running(x, d, found));
        return host;
    }

    /// <summary>The Session column only when the app has named one of them.</summary>
    private static Border Running(Ctx x, AppDefinition d, List<(LiveSession Session, string? Name)> found)
    {
        var named = found.Any(f => f.Name != null);
        Col[] cols = [new(T.Get("projects.column.project"), "2*"), new(T.Get("provider.model"), "2*"), new(T.Get("sessions.context"), "2*"), new(T.Get("sessions.lastReply"), "1*", true)];
        return Section("chat_multiple", T.Get("sessions.running"), Table.Build(
            named ? [new Col(T.Get("project.column.session"), "3*"), .. cols] : cols,
            found.Select(f =>
            {
                var s = f.Session;
                List<Control> cells =
                [
                    Txt(s.Project.Length > 0 ? s.Project : "–", TextSize.Body, !named), Txt(s.Model, TextSize.TableCell), Fill(s),
                    Txt(s.Modified.ToString("t"), TextSize.TableCell)
                ];
                if (named)
                {
                    cells.Insert(0, Txt(f.Name ?? "–", TextSize.Body, true));
                }

                return new TableRow([.. cells], () => x.OpenSession(d.Id, s.Path));
            })));
    }

    private static TextBlock Fill(LiveSession s) => s.Percent is { } p
        ? Txt(p >= LiveSession.WarnAt ? T.Get("sessions.fillSoon", ("percent", p.ToString("0")), ("window", UsageCard.Fmt(s.Window!.Value))) : T.Get("sessions.fill", ("percent", p.ToString("0")), ("window", UsageCard.Fmt(s.Window!.Value))), TextSize.Description, false, p >= LiveSession.WarnAt ? WarningKey : W.Text)
        : Txt(T.Get("common.tokens", ("tokens", UsageCard.Fmt(s.Used))), TextSize.Description);
}
