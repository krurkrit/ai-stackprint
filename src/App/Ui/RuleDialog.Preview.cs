// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// The rule checked with an app's last reading (<see cref="AlertRules.Preview"/>): a mark beside each line and group, the alert it would send now, and
/// Send a test, which shows it (or the rule in words) with "(test)" in the title and marks nothing sent.
/// </summary>
internal sealed partial class RuleDialog
{
    private readonly ComboBox _previewPick = new();
    private Alert? _instructions, _spend, _signIn;
    private List<AppUsage>? _usage;
    private bool _readingUsage;
    private readonly TextBlock _previewHead = Txt("", TextSize.Badge, true).With(t => t.TextWrapping = TextWrapping.Wrap);
    private readonly StackPanel _toast = new() { Spacing = Space.XXS };
    private readonly TextBlock _verdict = Txt("", TextSize.Description, false, Muted).With(t => t.TextWrapping = TextWrapping.Wrap);
    private readonly TextBlock _sent = Txt("", TextSize.Description, false, Muted);
    private List<string> _previewApps = [];
    private AlertPreview? _check;

    /// <summary>The app whose reading the preview uses: the rule's app, or for "all apps" the one picked beside it.</summary>
    private string? PreviewApp => _r.App != AlertRules.AllApps ? _r.App : _previewPick.SelectedIndex >= 0 && _previewPick.SelectedIndex < _previewApps.Count ? _previewApps[_previewPick.SelectedIndex] : null;

    /// <summary>The last check (tests).</summary>
    internal AlertPreview? Check => _check;

    private Control PreviewPanel()
    {
        _previewApps = [.. _x.S.Settings.LimitsEnabled.Where(a => _x.Limits?.Status(a).Data != null)];
        _previewPick.ItemsSource = _previewApps.Select(a => "preview: " + _x.AppName(a)).ToList();
        _previewPick.SelectedIndex = _previewApps.Count > 0 ? 0 : -1;
        _previewPick.SelectionChanged += (_, _) => Refresh();
        var box = new Border
        {
            CornerRadius = new CornerRadius(Radius.L),
            Padding = new Thickness(Space.L),
            BorderThickness = new Thickness(Stroke.Thin),
            Child = _toast
        }.Themed(Border.BackgroundProperty, Surface).Themed(Border.BorderBrushProperty, BorderKey);
        var test = Btn("Send a test", SendTest, false, "alert_on");
        return new StackPanel { Spacing = Space.S, Children = { _previewHead, box, _verdict, Row(test, _sent) } };
    }

    private void UpdatePreview()
    {
        _previewPick.IsVisible = _r.App == AlertRules.AllApps && _previewApps.Count > 0 && _r.Event is not (AlertRuleCheck.InstructionsEvent or AlertRuleCheck.SpendEvent);
        var app = PreviewApp;
        var data = app == null ? null : _x.Limits?.Status(app).Data;
        _check = app != null && data != null
            ? AlertRules.Preview(_r, app, _x.AppName(app), data, _x.Limits!.History.Readings(app), DateTime.Now)
            : null;
        foreach (var (node, host) in _marks)
        {
            host.Content = _check?.Checks.GetValueOrDefault(node) is { } c ? MarkOf(c) : null;
        }

        _toast.Children.Clear();
        if (_r.Event == AlertRuleCheck.InstructionsEvent)
        {
            PreviewInstructions();
            return;
        }

        if (_r.Event == AlertRuleCheck.SpendEvent)
        {
            PreviewSpend();
            return;
        }

        if (_r.Event == AlertRuleCheck.SignInEvent)
        {
            var name = app == null ? "The app" : _x.AppName(app);
            _signIn = SignInAlerts.Make(_r, app ?? "", name, "");
            _previewHead.Text = app == null ? "If an app's provider refuses its saved sign-in" : $"If {name}'s provider refuses its saved sign-in";
            _toast.Children.Add(Txt(_signIn.Title, TextSize.Badge, true));
            _toast.Children.Add(Txt(_signIn.Text, TextSize.Description).With(t => t.TextWrapping = TextWrapping.Wrap));
            _verdict.Text = $"Its button, {_signIn.Open}, opens the app's page with Sign in; the alert never runs the sign-in.";
            return;
        }

        if (_r.Event != null)
        {
            _previewHead.Text = "With the next reading";
            _toast.Children.Add(Txt($"Sends when the {AlertRuleText.Window(_r.Window).ToLowerInvariant()} resets: the use it reached, and the next reset.", TextSize.Description, false, Muted));
            _verdict.Text = "";
            return;
        }

        if (_check == null)
        {
            _previewHead.Text = app == null ? "No app has live limits on" : $"No reading from {_x.AppName(app)} yet";
            _toast.Children.Add(Txt("Turn on live limits for an app (Settings › Usage limits) to see what this rule would send with its reading.", TextSize.Description, false, Muted)
                .With(t => t.TextWrapping = TextWrapping.Wrap));
            _verdict.Text = "";
            return;
        }

        _previewHead.Text = $"With {_x.AppName(app!)}'s reading at {(_check.At.Kind == DateTimeKind.Utc ? _check.At.ToLocalTime() : _check.At):HH:mm}: each line and group above says whether it is true now (point at it for the value)";
        if (_check.Alert is { } a)
        {
            _toast.Children.Add(Txt(a.Title, TextSize.Badge, true));
            _toast.Children.Add(Txt(a.Text, TextSize.Description).With(t => t.TextWrapping = TextWrapping.Wrap));
            if (a.Note != null)
            {
                _toast.Children.Add(Txt(a.Note, TextSize.Description, false, Muted).With(t => t.TextWrapping = TextWrapping.Wrap));
            }

            _verdict.Text = "It would send now, once per its window (unless it sent already, or outside its hours).";
        }
        else
        {
            _toast.Children.Add(Txt("Nothing: its conditions are not true now.", TextSize.Description, false, Muted));
            _verdict.Text = "It would not send now.";
        }
    }

    /// <summary>The alert for the fullest project with the last projects' checks, or that none reaches the share.</summary>
    private void PreviewInstructions()
    {
        _instructions = ContextAlerts.Preview(_r, _x.S.ContextUses, _x.AppName)?.Alert;
        var count = ContextAlerts.Due(_r, _x.S.ContextUses).Select(u => u.Project).Distinct().Count();
        _previewHead.Text = _x.S.HealthReady ? "With the last projects' checks" : "Checking projects…";
        if (_instructions is { } a)
        {
            _toast.Children.Add(Txt(a.Title, TextSize.Badge, true));
            _toast.Children.Add(Txt(a.Text, TextSize.Description).With(t => t.TextWrapping = TextWrapping.Wrap));
            if (a.Note != null)
            {
                _toast.Children.Add(Txt(a.Note, TextSize.Description, false, Muted).With(t => t.TextWrapping = TextWrapping.Wrap));
            }

            _verdict.Text = count == 1 ? "It would send this now, once (and again if the files go over the limit)."
                : $"It would send one alert per project now: {count:N0} projects.";
        }
        else
        {
            _toast.Children.Add(Txt("Nothing: no project's instruction files reach this share of an app's limit.", TextSize.Description, false, Muted)
                .With(t => t.TextWrapping = TextWrapping.Wrap));
            _verdict.Text = "It would not send now.";
        }
    }

    /// <summary>What was spent in the rule's period, and the alert when that reaches the amount. The month's logs are read once per dialog.</summary>
    private void PreviewSpend()
    {
        _spend = null;
        _verdict.Text = "";
        if (_usage == null)
        {
            _previewHead.Text = "With your logs";
            _toast.Children.Add(Busy.Inline(true, "Reading logs…"));
            if (!_readingUsage)
            {
                _readingUsage = true;
                Fire.Forget(ReadUsage());
            }

            return;
        }

        var today = DateOnly.FromDateTime(DateTime.Today);
        var spent = SpendAlerts.Money(Math.Round(SpendAlerts.Spent(_r, _usage, today), 2));
        _previewHead.Text = $"Estimated from your logs: {spent} {(_r.Window == SpendAlerts.Month ? "this month" : "today")}";
        _spend = SpendAlerts.Make(_r, _usage, _x.AppName, today);
        if (_spend is { } a)
        {
            _toast.Children.Add(Txt(a.Title, TextSize.Badge, true));
            _toast.Children.Add(Txt(a.Text, TextSize.Description).With(t => t.TextWrapping = TextWrapping.Wrap));
            if (a.Note != null)
            {
                _toast.Children.Add(Txt(a.Note, TextSize.Description, false, Muted).With(t => t.TextWrapping = TextWrapping.Wrap));
            }

            _verdict.Text = $"It would send now, once per {SpendAlerts.PeriodName(_r.Window)} (unless it sent already, or outside its hours).";
        }
        else
        {
            _toast.Children.Add(Txt("Nothing: the amount is not reached.", TextSize.Description, false, Muted));
            _verdict.Text = "It would not send now.";
        }
    }

    private async Task ReadUsage()
    {
        var defs = LimitAccounts.With(_x.S.Defs, _x.S.Settings);
        var projects = _x.S.Projects.ToList();
        var since = SpendAlerts.Start(SpendAlerts.Month, DateOnly.FromDateTime(DateTime.Today)).ToDateTime(TimeOnly.MinValue);
        try
        {
            _usage = await Task.Run(() => UsageReport.Compute(defs, projects, since, default, _x.Archive));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            _usage = [];
        }

        ShowProjects();
        Refresh();
    }

    /// <summary>"true" with a green dot, "false" with a ring, or "left out"; the value now as a tip.</summary>
    private static Control MarkOf(AlertNodeCheck c)
    {
        Control mark = c.Met switch
        {
            true => WithDot(Dot(SuccessMark), "true", TextSize.Description),
            false => WithDot(Ring(Muted), "false", TextSize.Description).Themed(TextBlock.ForegroundProperty, Muted),
            null => Txt("left out", TextSize.Description, false, Muted)
        };
        ToolTip.SetTip(mark, (c.Met switch { true => "True: ", false => "False: ", null => "Left out: " }) + c.Now);
        return mark;
    }

    /// <summary>Shows the alert the preview made, or the rule in words, as a notification with "(test)" in its title; no key is kept.</summary>
    private void SendTest()
    {
        var app = PreviewApp;
        var name = app == null ? "AI Stackprint" : _x.AppName(app);
        var made = _r.Event switch
        {
            AlertRuleCheck.InstructionsEvent => _instructions,
            AlertRuleCheck.SpendEvent => _spend,
            AlertRuleCheck.SignInEvent => _signIn,
            _ => _check?.Alert
        };
        var a = made ?? new Alert(AlertKind.Rule, "", app ?? "", $"{name}: {(_r.Name.Length > 0 ? _r.Name : "alert")}",
            AlertRuleText.Sentence(_r) + ".", false, _r.Note, !_r.Sound);
        Notifier.Current.Show(a with { Title = a.Title + " (test)", Key = "test|" + Guid.NewGuid().ToString("N") });
        _sent.Text = $"Sent at {DateTime.Now:HH:mm:ss}.";
    }
}
