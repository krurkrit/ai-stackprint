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
        var test = Btn(T.Get("rule.test.send"), SendTest, false, "alert_on");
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
            var name = app == null ? T.Get("rule.preview.theApp") : _x.AppName(app);
            _signIn = SignInAlerts.Make(_r, app ?? "", name, "");
            _previewHead.Text = app == null ? T.Get("rule.preview.signIn.any") : T.Get("rule.preview.signIn", ("app", name));
            _toast.Children.Add(Txt(T.Get(_signIn.Title), TextSize.Badge, true));
            _toast.Children.Add(Txt(T.Get(_signIn.Text), TextSize.Description).With(t => t.TextWrapping = TextWrapping.Wrap));
            _verdict.Text = T.Get("rule.preview.signIn.verdict", ("button", T.Said(_signIn.Open)));
            return;
        }

        if (_r.Event != null)
        {
            _previewHead.Text = T.Get("rule.preview.next");
            _toast.Children.Add(Txt(T.Get("rule.preview.resets.verdict", ("window", AlertRuleText.WindowInText(_r.Window))), TextSize.Description, false, Muted));
            _verdict.Text = "";
            return;
        }

        if (_check == null)
        {
            _previewHead.Text = app == null ? T.Get("rule.preview.noLimits") : T.Get("rule.preview.noReading", ("app", _x.AppName(app)));
            _toast.Children.Add(Txt(T.Get("rule.preview.turnOn"), TextSize.Description, false, Muted)
                .With(t => t.TextWrapping = TextWrapping.Wrap));
            _verdict.Text = "";
            return;
        }

        _previewHead.Text = T.Get("rule.preview.reading", ("app", _x.AppName(app!)), ("time", (_check.At.Kind == DateTimeKind.Utc ? _check.At.ToLocalTime() : _check.At).ToString("HH:mm")));
        if (_check.Alert is { } a)
        {
            _toast.Children.Add(Txt(T.Get(a.Title), TextSize.Badge, true));
            _toast.Children.Add(Txt(T.Get(a.Text), TextSize.Description).With(t => t.TextWrapping = TextWrapping.Wrap));
            if (a.Note != null)
            {
                _toast.Children.Add(Txt(a.Note, TextSize.Description, false, Muted).With(t => t.TextWrapping = TextWrapping.Wrap));
            }

            _verdict.Text = T.Get("rule.preview.sends");
        }
        else
        {
            _toast.Children.Add(Txt(T.Get("rule.preview.notTrue"), TextSize.Description, false, Muted));
            _verdict.Text = T.Get("rule.preview.sendsNot");
        }
    }

    /// <summary>The alert for the fullest project with the last projects' checks, or that none reaches the share.</summary>
    private void PreviewInstructions()
    {
        _instructions = ContextAlerts.Preview(_r, _x.S.ContextUses, _x.AppName)?.Alert;
        var count = ContextAlerts.Due(_r, _x.S.ContextUses).Select(u => u.Project).Distinct().Count();
        _previewHead.Text = _x.S.HealthReady ? T.Get("rule.preview.checked") : T.Get("rule.preview.checking");
        if (_instructions is { } a)
        {
            _toast.Children.Add(Txt(T.Get(a.Title), TextSize.Badge, true));
            _toast.Children.Add(Txt(T.Get(a.Text), TextSize.Description).With(t => t.TextWrapping = TextWrapping.Wrap));
            if (a.Note != null)
            {
                _toast.Children.Add(Txt(a.Note, TextSize.Description, false, Muted).With(t => t.TextWrapping = TextWrapping.Wrap));
            }

            _verdict.Text = count == 1 ? T.Get("rule.preview.sendsOnce")
                : T.Get("rule.preview.sendsEach", ("count", count));
        }
        else
        {
            _toast.Children.Add(Txt(T.Get("rule.preview.noProject"), TextSize.Description, false, Muted)
                .With(t => t.TextWrapping = TextWrapping.Wrap));
            _verdict.Text = T.Get("rule.preview.sendsNot");
        }
    }

    /// <summary>What was spent in the rule's period, and the alert when that reaches the amount. The month's logs are read once per dialog.</summary>
    private void PreviewSpend()
    {
        _spend = null;
        _verdict.Text = "";
        if (_usage == null)
        {
            _previewHead.Text = T.Get("rule.preview.logs");
            _toast.Children.Add(Busy.Inline(true, T.Get("usage.readingLogs")));
            if (!_readingUsage)
            {
                _readingUsage = true;
                Fire.Forget(ReadUsage());
            }

            return;
        }

        var today = DateOnly.FromDateTime(DateTime.Today);
        var spent = SpendAlerts.Money(Math.Round(SpendAlerts.Spent(_r, _usage, today), 2));
        _previewHead.Text = _r.Window == SpendAlerts.Month ? T.Get("rule.preview.spent.month", ("cost", spent)) : T.Get("rule.preview.spent.day", ("cost", spent));
        _spend = SpendAlerts.Make(_r, _usage, _x.AppName, today);
        if (_spend is { } a)
        {
            _toast.Children.Add(Txt(T.Get(a.Title), TextSize.Badge, true));
            _toast.Children.Add(Txt(T.Get(a.Text), TextSize.Description).With(t => t.TextWrapping = TextWrapping.Wrap));
            if (a.Note != null)
            {
                _toast.Children.Add(Txt(a.Note, TextSize.Description, false, Muted).With(t => t.TextWrapping = TextWrapping.Wrap));
            }

            _verdict.Text = _r.Window == SpendAlerts.Month ? T.Get("rule.preview.sends.month") : T.Get("rule.preview.sends.day");
        }
        else
        {
            _toast.Children.Add(Txt(T.Get("rule.preview.notReached"), TextSize.Description, false, Muted));
            _verdict.Text = T.Get("rule.preview.sendsNot");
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
            true => WithDot(Dot(SuccessMark), T.Get("rule.mark.true"), TextSize.Description),
            false => WithDot(Ring(Muted), T.Get("rule.mark.false"), TextSize.Description).Themed(TextBlock.ForegroundProperty, Muted),
            null => Txt(T.Get("rule.mark.leftOut"), TextSize.Description, false, Muted)
        };
        ToolTip.SetTip(mark, c.Met switch
        {
            true => T.Get("rule.mark.true.tip", ("value", c.Now)),
            false => T.Get("rule.mark.false.tip", ("value", c.Now)),
            null => T.Get("rule.mark.leftOut.tip", ("value", c.Now))
        });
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
        var a = made ?? new Alert(AlertKind.Rule, "", app ?? "", Phrase.Of("alert.title", ("about", name), ("rule", _r.Name.Length > 0 ? Phrase.Raw(_r.Name) : Phrase.Of("rule.alert"))),
            Phrase.Of("alert.because", ("reasons", AlertRuleText.Sentence(_r))), false, _r.Note, !_r.Sound);
        Notifier.Current.Show(a with { Title = Phrase.Of("rule.test", ("title", a.Title)), Key = "test|" + Guid.NewGuid().ToString("N") });
        _sent.Text = T.Get("rule.preview.sentAt", ("time", DateTime.Now.ToString("HH:mm:ss")));
    }
}
