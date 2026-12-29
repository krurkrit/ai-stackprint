// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// Settings › Network: everything that uses the network (<see cref="NetworkUses"/>), its hosts, what is sent, when it last checked, and its switch.
/// The switches change the same settings as the pages they come from, and ask first in the same dialogs.
/// </summary>
internal static class NetworkSection
{
    public static Control Build(Ctx x)
    {
        var limits = NetworkUses.Limits(x.S, x.Limits);
        var others = NetworkUses.Others(x.S);
        var (on, all) = (limits.Concat(others).Count(u => u.On), limits.Count + others.Count);
        var off = Btn(T.Get("network.turnAllOff"), () => Fire.Forget(TurnAllOff(x, on)), false, "dismiss");
        off.IsEnabled = on > 0;

        var body = new StackPanel
        {
            Spacing = Space.L,
            Children =
            {
                Txt(T.Get("network.count", ("on", on), ("total", all)), TextSize.Body, true),
                Txt(T.Get("network.nothingSent"), TextSize.Description, false, Muted),
                Title(T.Get("limits.settings.live"), TextSize.Body),
                Uses(x, limits, T.Get("network.limits.none"))
            }
        };
        if (NetworkUses.NotHere(x.S) is { Count: > 0 } missing)
        {
            body.Children.Add(Txt(T.Get("network.missing", ("apps", string.Join(", ", missing))), TextSize.Description, false, Muted));
        }

        body.Children.Add(Title(T.Get("network.updatesAndData"), TextSize.Body));
        body.Children.Add(Uses(x, others, ""));
        body.Children.Add(Title(T.Get("network.onPress"), TextSize.Body));
        body.Children.Add(Table.Build([new Col(T.Get("network.button"), "1*"), new Col(T.Get("network.whatHappens"), "2*")],
        [
            Press(T.Get("network.press.check"), T.Get("network.press.check.text", ("host", UpdateCheck.Host))),
            Press(T.Get("network.press.update"), T.Get("network.press.update.text", ("host", NetworkUses.Downloads))),
            Press(T.Get("network.press.languages"), T.Get("network.press.languages.text", ("host", UpdateCheck.Host))),
            Press(T.Get("network.press.install"), T.Get("network.press.install.text")),
            Press(T.Get("network.press.server"), T.Get("network.press.server.text")),
            Press(T.Get("limits.signIn"), T.Get("network.press.signIn.text")),
            Press(T.Get("network.press.links"), T.Get("network.press.links.text"))
        ]));
        return Section("cloud", T.Get("settings.page.network"), body, off);
    }

    private static TableRow Press(string button, string what) => new([Wrapped(button), Wrapped(what)]);

    private static TextBlock Wrapped(string text, string color = Text) => Txt(text, TextSize.TableCell, false, color).With(t => t.TextWrapping = Avalonia.Media.TextWrapping.Wrap);

    private static Control Uses(Ctx x, IReadOnlyList<NetworkUse> uses, string none) =>
        Table.Build([Cols.Name(T.Get("network.usedFor")), new Col(T.Get("network.host"), "2*", Min: 120), new Col(T.Get("network.sends"), "2.4*", Min: 120), Cols.Fixed(T.Get("network.lastCheck"), Widths.ColStatus), Cols.Fixed(T.Get("common.on"), Widths.ColStatus)], uses.Select(u => Row(x, u)), none);

    private static TableRow Row(Ctx x, NetworkUse u)
    {
        var name = new StackPanel { Children = { Txt(T.Get(u.Name), TextSize.Body, true) } };
        if (u.When is { } when)
        {
            name.Children.Add(Wrapped(T.Get(when), Muted));
        }

        var hosts = new StackPanel();
        foreach (var h in u.Hosts)
        {
            hosts.Children.Add(Mono(h.Replace(".", ".\u200B", StringComparison.Ordinal)).With(t =>   // a narrow column breaks a host only after a dot
            {
                t.TextWrapping = Avalonia.Media.TextWrapping.Wrap;
                ToolTip.SetTip(t, h);
            }));
        }

        if (u.Hosts.Count == 0)
        {
            hosts.Children.Add(Wrapped(T.Get("network.fileAddresses")));
        }

        Control sends = Wrapped(T.Get(u.Sends));
        if (u.Id is NetworkUses.Npm or NetworkUses.Skills)
        {
            var names = IconBtn("info", T.Get("network.showNames"), () => UpdateView.ShowAsked(x, u.Hosts[0]));
            Grid.SetColumn(names, 1);
            sends = new Grid { ColumnDefinitions = new("*,Auto"), Children = { sends, names } };   // the text wraps, the button always shows
        }

        var last = u.AsksAgain
            ? Wrapped(T.Get("network.asksAgain"), WarningKey).With(t => ToolTip.SetTip(t, T.Get("network.asksAgain.tip")))
            : Wrapped(u.LastCheck is { } at ? LimitsView.Ago(at) : "–", u.LastCheck == null ? Muted : Text);
        var sw = new ToggleSwitch { IsChecked = u.On, OnContent = "", OffContent = "" };
        Avalonia.Automation.AutomationProperties.SetName(sw, T.Get(u.Name));
        sw.IsCheckedChanged += (_, _) =>
        {
            if (sw.IsChecked != u.On)   // put back after Cancel: nothing changed
            {
                Fire.Forget(Change(x, u, sw));
            }
        };
        return new([name, hosts, sends, last, sw]);
    }

    private static async Task Change(Ctx x, NetworkUse u, ToggleSwitch sw)
    {
        var on = sw.IsChecked == true;
        if (on && u.App is { } app)
        {
            sw.IsChecked = false;
            LimitsView.Consent(x, app);   // turns it on and draws the page again once allowed
            return;
        }

        if (on && u.Id is (NetworkUses.Npm or NetworkUses.Skills) && !await UpdateView.TurnOnHost(x, u.Hosts[0]))
        {
            sw.IsChecked = false;
            return;
        }

        if (on && u.Id == NetworkUses.Benchmarks && string.IsNullOrWhiteSpace(x.S.State.BenchmarkKey))
        {
            sw.IsChecked = false;
            x.Go("Settings:Benchmarks");   // needs a key first
            return;
        }

        Set(x, u, on);
        SettingsStore.Save(x.S.Settings);
        if (on && u.Id == NetworkUses.Release)
        {
            UpdateView.Startup(x);
        }

        if (on && u.Id == NetworkUses.Languages)
        {
            Fire.Forget(LanguageSection.StartupAsync(x));
        }

        x.Refresh();
    }

    private static void Set(Ctx x, NetworkUse u, bool on)
    {
        var st = x.S.Settings;
        switch (u.Id)
        {
            case NetworkUses.Release:
                st.CheckUpdates = on;
                break;
            case NetworkUses.Languages:
                st.CheckLanguages = on;
                break;
            case NetworkUses.Npm or NetworkUses.Skills:
                UpdateSources.Allow(st, u.Hosts[0], on);
                break;
            case NetworkUses.Benchmarks:
                st.BenchmarksEnabled = on;
                break;
            case NetworkUses.Outages:
                st.CheckStatus = on;
                break;
            case NetworkUses.Images:
                st.LoadWebImages = on;
                break;
            default:
                st.LimitsEnabled.Remove(u.Id);   // on goes through its consent dialog
                break;
        }
    }

    private static async Task TurnAllOff(Ctx x, int on)
    {
        if (!await Dialogs.Confirm(x.Owner, on == 1 ? T.Get("network.off.one") : T.Get("network.off.many", ("count", on)),
            T.Get("network.off.text"), T.Get("network.off.button")))
        {
            return;
        }

        NetworkUses.TurnAllOff(x.S.Settings);
        SettingsStore.Save(x.S.Settings);
        x.S.Updates = UpdateReport.Empty;
        x.Refresh();
    }
}
