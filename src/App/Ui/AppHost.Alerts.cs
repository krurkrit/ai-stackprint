// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

namespace AiStackprint.Ui;

/// <summary>Limit alerts: decided by <see cref="AlertRules"/> after each reading and sent through <see cref="Notifier"/>, while the tray is on or the window is open.</summary>
internal sealed partial class AppHost
{
    public static readonly TimeSpan PauseFor = TimeSpan.FromHours(1);
    private readonly AlertRules _alerts = new();
    private bool? _registered;

    /// <summary>When paused alerts start again (UTC); null when they are not paused.</summary>
    public DateTime? AlertsPaused => S.State.AlertsPausedUntil is { } u && u > DateTime.UtcNow ? u : null;

    public void PauseAlerts(bool pause)
    {
        S.State.AlertsPausedUntil = pause ? DateTime.UtcNow + PauseFor : null;
        StateStore.Save(S.State);
        _tray?.Update();
    }

    /// <summary>Alerts can be sent: the switch is on and the tray is on, or the window is open.</summary>
    private bool AlertsOn => S.Settings.AlertsEnabled && !_perf && (TrayOn || _main is { InTray: false });

    private void RegisterAlerts()
    {
        Notifier.Message = Message;
        var on = S.Settings.AlertsEnabled && TrayOn;   // the system's entries are written only while the app runs in the tray
        if (!_perf && on != _registered)
        {
            _registered = on;
            Notifier.Current.Register(on);
        }
    }

    private void CheckAlerts(string appId)
    {
        var st = Limits.Status(appId);
        CheckSignIn(appId, st.State);
        if (st.State != LimitState.Ok || st.Data is not { Windows.Count: > 0 } data || S.Def(appId) is not { } d)
        {
            return;
        }

        var due = _alerts.Check(appId, d.Name, data, Limits.History.Readings(appId), S.Settings, S.State.AlertsSent, S.State.AlertsPausedUntil, DateTime.Now, DateTime.UtcNow, out var changed);
        if (!AlertsOn)
        {
            return;   // what it found is not sent later
        }

        if (changed)
        {
            StateStore.Save(S.State);
        }

        foreach (var a in due)
        {
            Notifier.Current.Show(a);
        }
    }

    /// <summary>The "needs sign-in" rules (<see cref="SignInAlerts"/>): after each reading, good or not. A good one re-arms them even while alerts cannot show.</summary>
    private void CheckSignIn(string appId, LimitState state)
    {
        if (S.Def(appId) is not { } d || (!AlertsOn && state != LimitState.Ok))
        {
            return;   // nothing is marked: it alerts at the next reading while alerts can show
        }

        var due = SignInAlerts.Check(S.Settings, appId, d.Name, state, S.State.AlertsSent, S.State.AlertsPausedUntil, DateTime.Now, DateTime.UtcNow, out var changed);
        if (changed)
        {
            StateStore.Save(S.State);
        }

        foreach (var a in due)
        {
            Notifier.Current.Show(a);
        }
    }

    /// <summary>
    /// After the projects' checks: the "instructions" rules (<see cref="ContextAlerts"/>) for the chains that reach their share of an app's limit.
    /// <paramref name="uses"/> are only those of the apps each project uses.
    /// </summary>
    public void CheckContextAlerts(IReadOnlyList<ContextUse> uses)
    {
        if (!AlertsOn)
        {
            return;   // nothing is marked as sent: they alert after a scan while alerts can show
        }

        var due = ContextAlerts.Check(S.Settings, uses, id => S.Def(id)?.Name ?? id, S.State.AlertsSent, S.State.AlertsPausedUntil, DateTime.Now, DateTime.UtcNow, out var changed);
        if (changed)
        {
            StateStore.Save(S.State);
        }

        foreach (var a in due)
        {
            Notifier.Current.Show(a);
        }
    }

    private static readonly TimeSpan _spendEvery = TimeSpan.FromMinutes(15);
    private DateTime _spendRead;
    private bool _spendReading;

    /// <summary>
    /// The "spend" rules (<see cref="SpendAlerts"/>), from the logs read in the background: after the projects' checks and a saved rule, and after a limit
    /// reading at most every 15 minutes (no timer of its own; also while the window is hidden). The logs are read only while such a rule is on.
    /// </summary>
    public void CheckSpend(bool afterReading = false) => Fire.Forget(CheckSpendAsync(afterReading));

    internal async Task CheckSpendAsync(bool afterReading = false)
    {
        var rules = SpendAlerts.Rules(S.Settings);
        if (rules.Count == 0 || !AlertsOn || _spendReading || (afterReading && DateTime.UtcNow - _spendRead < _spendEvery))
        {
            return;
        }

        _spendReading = true;
        _spendRead = DateTime.UtcNow;
        try
        {
            var today = DateOnly.FromDateTime(DateTime.Now);
            var since = rules.Min(r => SpendAlerts.Start(r.Window, today)).ToDateTime(TimeOnly.MinValue);
            var defs = LimitAccounts.With(S.Defs, S.Settings).Where(d => rules.Any(r => r.App == AlertRules.AllApps || r.App == d.Id)).ToList();
            var projects = S.Projects.ToList();
            var usage = await Task.Run(() => UsageReport.Compute(defs, projects, since, _stop.Token, Archive), _stop.Token);
            if (!AlertsOn)
            {
                return;
            }

            var due = SpendAlerts.Check(S.Settings, usage, id => S.Def(id)?.Name ?? id, S.State.AlertsSent, S.State.AlertsPausedUntil, DateTime.Now, DateTime.UtcNow, out var changed);
            if (changed)
            {
                StateStore.Save(S.State);
            }

            foreach (var a in due)
            {
                Notifier.Current.Show(a);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException or OperationCanceledException)
        {
            // checked again after the next scan or reading
        }
        finally
        {
            _spendReading = false;
        }
    }

    /// <summary>The main window was hidden with ×: the first time in a run, a notification says the app is still running.</summary>
    public bool WentToTray()
    {
        if (_inTrayTold)
        {
            return false;
        }

        _inTrayTold = true;
        if (_registered == true)
        {
            Notifier.Current.Show(InTrayAlert);   // a system notification (Action Center on Windows); a click opens the window
        }
        else
        {
            new TrayNotice(Quit).Show();   // no system notifications (alerts are off): our own pop-up, with Quit now
        }

        return true;
    }

    private bool _inTrayTold;

    /// <summary>What the notification says the first time in a run that × hides the window.</summary>
    public static readonly Alert InTrayAlert = new(AlertKind.InTray, "in-tray", "", "AI Stackprint is still running",
        "Open it again from the tray icon: click it, or right-click for the menu. Quit is in that menu too.", Pause: false);
}
