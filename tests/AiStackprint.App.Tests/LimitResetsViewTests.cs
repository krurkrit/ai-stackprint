// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;
using AiStackprint.Ui;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;

using Xunit;

namespace AiStackprint.App.Tests;

/// <summary>The Limit resets card on Plan &amp; limits: when it shows, what it says, its chart and scroll bar, in both themes.</summary>
public sealed class LimitResetsViewTests : IDisposable
{
    private readonly string _tmp = Directory.CreateTempSubdirectory("airesets-").FullName;
    private static readonly string? _out = Environment.GetEnvironmentVariable("STACKPRINT_SHOTS");
    private static readonly AppDefinition _codex = new()
    {
        Id = "codex-cli",
        Name = "Codex CLI",
        Limits = "codex"
    };

    public void Dispose()
    {
        Theme.Appearance(Application.Current!, SettingsStore.Defaults());
        Directory.Delete(_tmp, true);
    }

    /// <summary>A weekly window with 5 days left and 30% used, and the given resets (days from now); the live status is seeded, so nothing is asked.</summary>
    private Ctx Seeded(params double[] expiresInDays)
    {
        var now = DateTime.Now;
        var s = new AppState();
        var x = new Ctx(s, new Window(), _ => { }, () => { }) { Limits = new LimitsService(() => s.Settings, new LimitHistory(Path.Combine(_tmp, Guid.NewGuid() + ".json"))) };
        var windows = new List<LimitWindow> { new("5-hour", 10, now.AddHours(3)), new("Weekly", 30, now.AddDays(5)) };
        x.Limits.History.Add(_codex.Id, new LimitReading(now.AddHours(-12), [new("Weekly", 22, now.AddDays(5))]), now);
        var resets = expiresInDays.Select(d => new LimitReset(now.AddDays(d), now.AddDays(d - 30), "Full reset (Weekly + 5 hr)")).ToList();
        x.Limits.Seed(_codex.Id, new(LimitState.Ok, new("Plus", windows, now, null, false, resets), null, null, false));
        return x;
    }

    private static Window Show(Control c, string theme)
    {
        var settings = SettingsStore.Defaults();
        settings.Theme = theme;
        Theme.Appearance(Application.Current!, settings);
        return Ui.Show(new Border { Child = c, Padding = new Thickness(Space.XXL) }.Themed(Border.BackgroundProperty, W.Surface));
    }

    private static void Shot(Window w, string name)
    {
        using var frame = w.CaptureRenderedFrame();
        Assert.NotNull(frame);
        if (_out != null)
        {
            Directory.CreateDirectory(_out);
#pragma warning disable CS0618 // Save(path) writes a PNG; see ScreenshotTests.Shot
            frame.Save(Path.Combine(_out, name + ".png"));
#pragma warning restore CS0618
        }
    }

    [AvaloniaFact]
    public void Two_resets_get_their_lines_a_pace_to_each_and_a_scroll_bar()
    {
        foreach (var theme in new[] { "Light", "Dark" })
        {
            var w = Show(LimitsView.ResetsCard(Seeded(9.6, 23), _codex)!, theme);
            var texts = string.Join(" | ", Ui.Texts(w));
            Assert.Contains("Limit resets", texts);
            Assert.Contains("2 limit resets to use before they expire", texts);
            Assert.Contains("Weekly use", texts);
            Assert.Contains("Weekly pace", texts);
            Assert.Contains("Pace to the next reset", texts);
            Assert.Contains("Reset expires", texts);
            Assert.Contains("Reset 1 · ", texts);
            Assert.Contains("Reset 2 · ", texts);
            Assert.Contains("a day from the weekly reset", texts);
            Assert.Contains("this app never uses a reset for you", texts);
            Assert.Contains("chatgpt.com", texts);

            var chart = w.GetVisualDescendants().OfType<ResetChart>().Single();
            var bar = w.GetVisualDescendants().OfType<ScrollBar>().Single(b => b.Orientation == Avalonia.Layout.Orientation.Horizontal && b.IsVisible && b.Maximum > 0);
            Assert.Equal(7, chart.ViewDays, 6);
            Assert.True(chart.Days > 23);
            Assert.Equal(chart.Days - chart.ViewDays, bar.Maximum, 6);
            Assert.Equal(PaceChart.HeightFor(chart.Bounds.Width), chart.Bounds.Height, 6);   // the Weekly chart's height at this width
            Shot(w, $"feature-limit-resets-{theme.ToLowerInvariant()}");

            bar.Value = 3;
            Assert.Equal(3, chart.Scroll, 6);
            chart.Scroll = 1e6;
            Assert.Equal(chart.Days - chart.ViewDays, chart.Scroll, 6);   // never past the last day
            Assert.Equal(bar.Maximum, bar.Value, 6);
            Shot(w, $"feature-limit-resets-scrolled-{theme.ToLowerInvariant()}");
            chart.Scroll = -5;
            Assert.Equal(0, chart.Scroll);
            w.Close();
        }
    }

    [AvaloniaFact]
    public void The_wheel_scrolls_sideways_and_a_plain_wheel_is_left_to_the_page()
    {
        var w = Show(LimitsView.ResetsCard(Seeded(9.6, 23), _codex)!, "Light");
        var chart = w.GetVisualDescendants().OfType<ResetChart>().Single();
        PointerWheelEventArgs Wheel(KeyModifiers keys, Vector delta) => new(chart, new Pointer(1, PointerType.Mouse, true), w, new Point(100, 100), 0, new PointerPointProperties(), keys, delta) { RoutedEvent = InputElement.PointerWheelChangedEvent };
        var plain = Wheel(KeyModifiers.None, new Vector(0, -1));
        chart.RaiseEvent(plain);
        Assert.Equal(0, chart.Scroll);   // the page scrolls
        Assert.False(plain.Handled);
        var shift = Wheel(KeyModifiers.Shift, new Vector(0, -1));
        chart.RaiseEvent(shift);
        Assert.True(chart.Scroll > 0);   // wheel down: later days
        Assert.True(shift.Handled);
        chart.RaiseEvent(Wheel(KeyModifiers.None, new Vector(1, 0)));   // a sideways wheel: back
        Assert.Equal(0, chart.Scroll, 6);
        w.Close();
    }

    [AvaloniaFact]
    public void One_reset_has_its_line_but_no_pace_line_and_one_that_expires_this_week_is_paced_from_now()
    {
        var w = Show(LimitsView.ResetsCard(Seeded(2), _codex)!, "Light");
        var texts = string.Join(" | ", Ui.Texts(w));
        Assert.Contains("1 limit reset to use before it expires", texts);
        Assert.DoesNotContain("Pace to the next reset", texts);
        Assert.Contains("Reset · ", texts);
        Assert.Contains("% a day from now reaches the cap in time", texts);   // 70 % left over 2 days
        Assert.Contains("35% a day", texts);
        var chart = w.GetVisualDescendants().OfType<ResetChart>().Single();
        Assert.Equal(chart.ViewDays, chart.Days);   // it all fits: nothing to scroll
        Assert.DoesNotContain(w.GetVisualDescendants().OfType<ScrollBar>(), b => b.IsVisible && b.Orientation == Avalonia.Layout.Orientation.Horizontal && b.Maximum > 0);
        Shot(w, "feature-limit-resets-one-light");
        w.Close();
    }

    [AvaloniaFact]
    public void No_card_without_a_reset_to_use_or_a_weekly_window()
    {
        Assert.Null(LimitsView.ResetsCard(Seeded(), _codex));   // a list with none
        var now = DateTime.Now;
        var s = new AppState();
        var x = new Ctx(s, new Window(), _ => { }, () => { }) { Limits = new LimitsService(() => s.Settings, new LimitHistory(Path.Combine(_tmp, "n.json"))) };
        Assert.Null(LimitsView.ResetsCard(x, _codex));   // nothing read yet
        x.Limits.Seed(_codex.Id, new(LimitState.Ok, new("Plus", [new("5-hour", 10, now.AddHours(3))], now, null, false, [new(now.AddDays(3), null, "Reset")]), null, null, false));
        Assert.Null(LimitsView.ResetsCard(x, _codex));   // paced against the weekly window only
        x.Limits.Seed(_codex.Id, new(LimitState.Ok, new("Plus", [new("Weekly", 10, now.AddDays(3))], now, null, false, [new(now.AddMinutes(-5), null, "Gone")]), null, null, false));
        Assert.Null(LimitsView.ResetsCard(x, _codex));   // it has expired since the list was read
    }

    [AvaloniaFact]
    public void The_plan_card_is_followed_by_the_resets_card_when_there_are_resets()
    {
        var w = Show(LimitsView.Card(Seeded(9.6, 23), _codex), "Light");
        var texts = string.Join(" | ", Ui.Texts(w));
        Assert.Contains("Plan & limits", texts);
        Assert.Contains("Limit resets", texts);
        Assert.Single(w.GetVisualDescendants().OfType<ResetChart>());
        w.Close();
        var none = Show(LimitsView.Card(Seeded(), _codex), "Light");
        Assert.Empty(none.GetVisualDescendants().OfType<ResetChart>());
        Assert.DoesNotContain("Limit resets", string.Join(" | ", Ui.Texts(none)));
        none.Close();
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void The_line_of_text_says_when_and_how_fast()
    {
        var now = new DateTime(2026, 12, 3, 15, 0, 0, DateTimeKind.Local);
        var later = new ResetLine(new(new(2026, 12, 13, 5, 30, 0, DateTimeKind.Local), null, "r"), new(2026, 12, 9, 11, 31, 0, DateTimeKind.Local), 26.7, false);
        var text = LimitsView.Describe(later, 1, 2, now);
        Assert.StartsWith("Reset 1 · ", text);
        Assert.Contains("(in 9 d 14 h)", text);
        Assert.Contains("27% a day from the weekly reset (", text);
        Assert.StartsWith("Reset · ", LimitsView.Describe(later, 1, 1, now));
        Assert.Contains("you are at the cap: use it now", LimitsView.Describe(later with { PerDay = 0, InThisWindow = true }, 2, 2, now));
    }
}
