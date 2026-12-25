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
        return Section("chat_multiple", "Every session", body);
    }

    private void Fill(ContentControl body, AppDefinition def)
    {
        var files = _files.ToList();
        var since = DateTime.Today.AddDays(1 - _dotDays);
        Busy.Into(body, "Reading sessions…", ct => Merged(def, UsageStats.Compute(files, since, ct), since), r =>
        {
            var sessions = (r.Spans ?? []).Where(s => s.End >= since).ToList();
            var period = Segmented([("90 days", "90"), ("30 days", "30"), ("7 days", "7")], _dotDays.ToString(), v =>
            {
                _dotDays = int.Parse(v);
                Fill(body, def);
            });
            var metric = Segmented([("Minutes", "m"), ("Tokens", "t")], _dotTokens ? "t" : "m", v =>
            {
                _dotTokens = v == "t";
                Fill(body, def);
            });
            var what = sessions.Count == 0
                ? "No session of this app in this period."
                : $"{sessions.Count:N0} sessions, by weekday. A dot is a session: its height is its {(_dotTokens ? "tokens" : "minutes in use, pauses over 30 minutes counted as 30")}, its size its tokens. Hover for what it was, click to open it."
                    + (sessions.Any(SessionDots.Kept) ? " Faded dots are kept by AI Stackprint: the tool no longer has the conversation." : "");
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
