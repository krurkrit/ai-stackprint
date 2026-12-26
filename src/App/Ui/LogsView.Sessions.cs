// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>"Every session" on the Logs page: a dot per session by weekday (<see cref="SessionDots"/>), for apps whose logs the usage parsers read.</summary>
internal partial class LogsView
{
    private int _dotDays = 30;
    private bool _dotTokens;

    /// <summary>The card, or null for an app whose logs have no usage parser or while the files are still being read.</summary>
    private Control? Dots(AppDefinition def, bool loading)
    {
        if (loading || !UsageStats.Supports(def) || _files.Count == 0)
        {
            return null;
        }

        var body = new ContentControl();
        Fill(body, def);
        return Section("chat_multiple", T.Get("logs.sessions"), body);
    }

    private void Fill(ContentControl body, AppDefinition def)
    {
        var files = _files.ToList();
        var since = DateTime.Today.AddDays(1 - _dotDays);
        Busy.Into(body, T.Get("logs.sessions.reading"), ct => Merged(def, UsageStats.Compute(files, since, ct), since), r =>
        {
            var sessions = (r.Spans ?? []).Where(s => s.End >= since).ToList();
            var period = Segmented([(T.Get("common.days", ("count", 90)), "90"), (T.Get("common.days", ("count", 30)), "30"), (T.Get("common.days", ("count", 7)), "7")], _dotDays.ToString(), v =>
            {
                _dotDays = int.Parse(v);
                Fill(body, def);
            });
            var metric = Segmented([(T.Get("logs.sessions.minutes"), "m"), (T.Get("usage.tokens"), "t")], _dotTokens ? "t" : "m", v =>
            {
                _dotTokens = v == "t";
                Fill(body, def);
            });
            var what = sessions.Count == 0
                ? T.Get("logs.sessions.none")
                : (_dotTokens ? T.Get("logs.sessions.byTokens", ("count", sessions.Count)) : T.Get("logs.sessions.byMinutes", ("count", sessions.Count)))
                    + (sessions.Any(SessionDots.Kept) ? " " + T.Get("logs.sessions.kept") : "");
            var head = LegendRow(Txt(what, TextSize.Description, false, Muted), Row(period, metric));
            if (sessions.Count == 0)
            {
                return head;
            }

            return new StackPanel
            {
                Spacing = Space.L,
                Children = { head, new SessionDots(sessions, _dotTokens, _names, s => OpenDot(def, s)) }
            };
        });
    }

    /// <summary>The read with the sessions the archive keeps of days the logs lost (see <see cref="UsageArchive"/>).</summary>
    private UsageResult Merged(AppDefinition def, UsageResult read, DateTime since) => x.Archive?.Apply(def.Id, read, since) ?? read;

    private void OpenDot(AppDefinition def, SessionUse s)
    {
        if (_files.FirstOrDefault(f => f.Path == s.Path) is { } file)
        {
            Open(def, file, true);
            _viewerHost.BringIntoView();
        }
    }
}
