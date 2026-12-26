// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Layout;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>Plan and live limits: a card on the app page and a strip on the dashboard. The last reading stays on screen while a refresh runs.</summary>
internal static partial class LimitsView
{
    public static bool Has(AppDefinition d) => LimitProviders.Find(d.Limits) != null;

    /// <summary>App page card; nothing for apps without a provider.</summary>
    public static Control Card(Ctx x, AppDefinition d)
    {
        if (!Has(d))
        {
            return new Panel();
        }

        var host = new ContentControl();
        var resets = new ContentControl();   // the Limit resets card: only while the app lists resets to use
        void Render()
        {
            host.Content = Body(x, d, compact: false);
            resets.Content = d.AccountOf == null ? ResetsCard(x, d) : null;
            resets.IsVisible = resets.Content != null;
        }

        Render();
        var refresh = IconBtn("arrow_sync", T.Get("limits.refresh"), () => x.Limits.Request(d, x.S.Projects, force: true));
        var buttons = AccountButtons(x, d, refresh);
        var card = Section("top_speed", d.AccountOf == null ? "Plan & limits" : "Plan & limits · " + AccountName(d), host, AlertMe(x, d) is { } alert ? Row(alert, buttons) : buttons);
        card.AttachedToVisualTree += (_, _) =>
        {
            MainWindow.LimitsChanged += Render;
            x.Limits.Request(d, x.S.Projects);
        };
        card.DetachedFromVisualTree += (_, _) => MainWindow.LimitsChanged -= Render;
        var all = new StackPanel { Spacing = Space.XXL, Children = { card, resets } };
        if (d.AccountOf == null)
        {
            all.Children.AddRange(x.S.LimitDefs.Where(a => a.AccountOf == d.Id).Select(a => Card(x, a)));
        }

        return all;
    }

    /// <summary>Dashboard, beside Apps by category: per installed app with a provider, its name above its limits.</summary>
    public static Control Strip(Ctx x)
    {
        var apps = x.S.LimitDefs.Where(d => Has(d) && x.Info(d.AccountOf ?? d.Id)?.Installed == true && x.ShownApps.Any(a => a.Id == (d.AccountOf ?? d.Id))).ToList();
        // Three cells side by side (the card is three quarters of the page): the numbers, then the apps
        var host = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*,*"), ColumnSpacing = Space.XXXL, RowSpacing = Space.XL };
        var at = 0;   // the next free column, counted across rows
        Action render = () => { };
        var numbers = NumberCells(x, apps.Count, () => render());
        void Place(Control cell)
        {
            if (at % 3 == 0)
            {
                host.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            }

            Grid.SetColumn(cell, at % 3);
            Grid.SetRow(cell, at / 3);
            host.Children.Add(cell);
            at += Grid.GetColumnSpan(cell);
        }

        if (apps.Count == 0)
        {
            // Say why no limits show, and which apps would
            var known = x.S.Defs.Where(Has).Select(d => d.Name).Order(StringComparer.OrdinalIgnoreCase).ToList();
            var why = known.Count == 0 ? T.Get("limits.none.apps")
                : T.Get("limits.none.supported", ("apps", string.Join(", ", known)));
            numbers.ForEach(Place);
            var note = Txt(why, TextSize.Description, false, Muted).With(t => t.TextWrapping = Avalonia.Media.TextWrapping.Wrap);
            Grid.SetColumnSpan(note, 3);
            void Lay()
            {
                host.Children.Clear();
                host.RowDefinitions.Clear();
                at = 0;
                numbers.ForEach(Place);
                at = (at + 2) / 3 * 3;   // a row of its own
                Place(note);
            }

            render = Lay;
            Lay();
            return Section("data_pie", T.Get("usage.title"), host);
        }

        void Render()
        {
            host.Children.Clear();
            host.RowDefinitions.Clear();
            at = 0;
            numbers.ForEach(Place);
            foreach (var d in apps)
            {
                var g = new StackPanel { Spacing = Space.M };   // the app's name above its limits
                g.Children.Add(new Border
                {
                    Background = Avalonia.Media.Brushes.Transparent,
                    Cursor = Hand,
                    Child = AppName(d.Logo, d.Category, d.Name, Sizes.LogoS),
                    HorizontalAlignment = HorizontalAlignment.Left
                }
                    .With(b => b.PointerReleased += (_, _) => x.Go("Usage:" + d.Id))
                    .Keys(() => x.Go("Usage:" + d.Id)));
                g.Children.Add(Body(x, d, compact: true));
                Place(g);
            }
        }
        render = Render;
        Render();
        var card = Section("data_pie", T.Get("usage.title"), host);
        card.AttachedToVisualTree += (_, _) =>
        {
            MainWindow.LimitsChanged += Render;
            foreach (var d in apps) { x.Limits.Request(d, x.S.Projects); }
        };
        card.DetachedFromVisualTree += (_, _) => MainWindow.LimitsChanged -= Render;
        return card;
    }

    /// <summary>The provider's outage, when asked for and there is one; takes no room otherwise.</summary>
    private static ContentControl Outage(string provider)
    {
        var host = new ContentControl { IsVisible = false };
        Fire.Forget(Show());
        return host;

        async Task Show()
        {
            if (await ProviderStatus.Outage(provider) is { } outage)
            {
                host.Content = Txt(T.Get("limits.outage", ("message", outage)), TextSize.Badge, true, WarningKey);
                host.IsVisible = true;
            }
        }
    }

    private static StackPanel Body(Ctx x, AppDefinition d, bool compact)
    {
        var st = x.Limits.Status(d.Id);
        var on = x.Limits.Enabled(d.Id);
        var sp = new StackPanel { Spacing = compact ? 6 : 10 };
        if (x.S.Settings.CheckStatus && LimitProviders.Find(d.Limits) is { } provider)
        {
            sp.Children.Add(Outage(provider.Id));
        }

        if (st.Data == null)
        {
            if (st.Busy)
            {
                sp.Children.Add(Busy.Loading(T.Get("limits.asking", ("host", LimitProviders.Find(d.Limits)!.Host))));
                return sp;
            }
            if (!on)
            {
                sp.Children.Add(Wrapped(Txt(T.Get("limits.off"), TextSize.Description, false, Muted), Btn(T.Get("limits.turnOn"), () => Consent(x, d), false, "data_pie").With(b => b.MinHeight = Sizes.CompactControl)));
                return sp;
            }
        }
        var updated = x.Limits.Fetched(d.Id) is { } at ? Busy.Inline(st.Busy, on ? T.Get("limits.updated", ("ago", Ago(at))) : T.Get("limits.updatedOff", ("ago", Ago(at)))) : null;
        if (st.Data is { } s)
        {
            var head = new List<Control>();
            if (s.Plan != null)
            {
                head.Add(Chip(s.Plan, AccentKeyForPlan));
            }

            if (!compact && x.S.Settings.ShowAccount && st.Account is { } account)
            {
                head.Add(Txt(account, TextSize.Description, false, Muted).With(t =>
                {
                    if (st.SignInExpires is { } until)
                    {
                        ToolTip.SetTip(t, T.Get("limits.validUntil", ("time", T.Date(until.ToLocalTime(), "date.weekdayTimeOnly"))));
                    }
                }));
            }

            if (s.FromLogs)
            {
                head.Add(Txt(T.Get("limits.fromLog"), TextSize.Description, false, Muted));
            }

            // The age shares the plan's line
            if (updated != null)
            {
                head.Add(updated);
                updated = null;
            }

            if (head.Count > 0)
            {
                sp.Children.Add(Wrapped([.. head]));
            }

            foreach (var w in s.Windows)
            {
                sp.Children.Add(Window(w, st.Previous, s, compact));
            }

            if (s.Windows.Count == 0)
            {
                sp.Children.Add(Txt(s.Note is { } said ? T.Get(said) : T.Get("limits.none"), TextSize.Description, false, Muted));
            }
            else if (s.Note != null && !compact)
            {
                sp.Children.Add(Txt(T.Get(s.Note), TextSize.Description, false, Muted));
            }

            if (!compact && d.AccountOf == null && Pace(x, d, s) is { } pace)
            {
                sp.Children.Add(pace);
            }
        }
        if (st.Message != null && st.State != LimitState.Ok)
        {
            // A grid, not a row: the message is a sentence and wraps beside its icon in a narrow cell
            var mark = Icon(st.State is LimitState.Off ? "info" : "warning", IconSize.S).Themed(TextElement.ForegroundProperty, st.State is LimitState.Off ? Muted : WarningMark);
            mark.VerticalAlignment = VerticalAlignment.Top;
            var message = Txt(T.Get(st.Message), TextSize.Description, false, Muted).With(t => t.TextWrapping = Avalonia.Media.TextWrapping.Wrap);
            Grid.SetColumn(message, 1);
            sp.Children.Add(new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), ColumnSpacing = Space.M, Children = { mark, message } });
        }

        if (on && st.State is (LimitState.NoSignIn or LimitState.Expired or LimitState.SignInAgain) && d.AccountFolder == null && LimitProviders.Find(d.Limits)?.SignIn is { } command)
        {
            sp.Children.Add(Btn(T.Get("limits.signIn"), () => SignIn(x, d, command), true, "arrow_right").With(b =>
            {
                b.MinHeight = Sizes.CompactControl;
                ToolTip.SetTip(b, SignInTip(d, command));
            }));
        }

        if (updated != null)
        {
            sp.Children.Add(updated);
        }

        return sp;
    }

    private const string AccentKeyForPlan = Accent;

    /// <summary>A row that breaks onto the next line when the room is narrow.</summary>
    private static WrapPanel Wrapped(params Control[] parts)
    {
        var p = new WrapPanel { ItemSpacing = Space.M, LineSpacing = Space.XS };
        foreach (var c in parts)
        {
            c.VerticalAlignment = VerticalAlignment.Center;
            p.Children.Add(c);
        }

        return p;
    }

    /// <summary>One window: name, percent used, reset, and when it fills at the current pace.</summary>
    private static StackPanel Window(LimitWindow w, LimitSnapshot? prev, LimitSnapshot now, bool compact)
    {
        var pct = Math.Clamp(w.UsedPercent, 0, 100);
        var bar = new Grid
        {
            Height = compact ? 6 : 8,
            ColumnDefinitions = new ColumnDefinitions($"{Math.Max(pct, 0.01)}*,{Math.Max(100 - pct, 0.01)}*")
        };
        bar.Children.Add(new Border { CornerRadius = new CornerRadius(Radius.S) }.Themed(Border.BackgroundProperty, pct >= 90 ? ErrorMark : pct >= 75 ? WarningMark : Accent));
        bar.Children.Add(new Border { CornerRadius = new CornerRadius(Radius.S) }.Themed(Border.BackgroundProperty, Subtle).With(b => Grid.SetColumn(b, 1)));
        var text = w.ResetsAt is { } r ? T.Get("limits.usedResets", ("percent", w.UsedPercent.ToString("0.#")), ("reset", Reset(r))) : T.Get("limits.used", ("percent", w.UsedPercent.ToString("0.#")));
        if (prev?.Windows.FirstOrDefault(p => p.Name == w.Name) is { } before && LimitsService.FullAt(before, prev.FetchedAt, w, now.FetchedAt) is { } full)
        {
            text += " · " + T.Get("limits.fullAbout", ("time", full.ToString("HH:mm")));
        }

        return new StackPanel
        {
            Spacing = Space.XS,
            // compact: a third of the card is narrow, so the figures go under the name when they do not fit beside it
            Children = { Wrapped(Txt(LimitNames.Window(w.Name), TextSize.Badge, true), Txt(text, TextSize.Description, false, Muted).With(t => t.TextWrapping = Avalonia.Media.TextWrapping.Wrap)), bar }
        };
    }
}
