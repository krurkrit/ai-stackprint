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
        var off = Btn("Turn all off", () => Fire.Forget(TurnAllOff(x, on)), false, "dismiss");
        off.IsEnabled = on > 0;

        var body = new StackPanel
        {
            Spacing = Space.L,
            Children =
            {
                Txt($"{on} of {all} are on.", TextSize.Body, true),
                Txt("Nothing is sent to AI Stackprint's makers: there is no account and no usage reporting. Every host that is asked sees your IP address, as with every request.", TextSize.Description, false, Muted),
                Title("Live limits", TextSize.Body),
                Uses(x, limits, "No app here shows its plan and limits.")
            }
        };
        if (NetworkUses.NotHere(x.S) is { Count: > 0 } missing)
        {
            body.Children.Add(Txt("Not found here, or hidden: " + string.Join(", ", missing) + ".", TextSize.Description, false, Muted));
        }

        body.Children.Add(Title("Updates and data", TextSize.Body));
        body.Children.Add(Uses(x, others, ""));
        body.Children.Add(Title("Only when you press a button", TextSize.Body));
        body.Children.Add(Table.Build([new Col("Button", "1*"), new Col("What happens", "2*")],
        [
            Press("Check now", $"Settings › Updates asks {UpdateCheck.Host} for the latest release and the model data, also while the daily check is off."),
            Press("Update now, Show earlier versions, Go back", $"Reads the list of versions, or downloads the one you chose, from {NetworkUses.Downloads}, which may hand over to GitHub's own download servers."),
            Press("Install or update an app, plugin or skill", "Runs that tool's own command, which uses the network its own way. The command is shown first."),
            Press("Sign in", "Opens a terminal with the app's own sign-in command. AI Stackprint does not see the sign-in."),
            Press("Links and crash reports", "Open in your browser. A crash report is only filled in: you send it.")
        ]));
        return Section("cloud", "Network", body, off);
    }

    private static TableRow Press(string button, string what) => new([Wrapped(button), Wrapped(what)]);

    private static TextBlock Wrapped(string text, string color = Text) => Txt(text, TextSize.TableCell, false, color).With(t => t.TextWrapping = Avalonia.Media.TextWrapping.Wrap);

    private static Control Uses(Ctx x, IReadOnlyList<NetworkUse> uses, string none) =>
        Table.Build([Cols.Name("Used for"), new Col("Host", "2*", Min: 120), new Col("What is sent", "2.4*", Min: 120), Cols.Fixed("Last check", Widths.ColStatus), Cols.Fixed("On", Widths.ColStatus)], uses.Select(u => Row(x, u)), none);

    private static TableRow Row(Ctx x, NetworkUse u)
    {
        var name = new StackPanel { Children = { Txt(u.Name, TextSize.Body, true) } };
        if (u.When != null)
        {
            name.Children.Add(Wrapped(u.When, Muted));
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
            hosts.Children.Add(Wrapped("The addresses in the file"));
        }

        Control sends = Wrapped(u.Sends);
        if (u.Id is NetworkUses.Npm or NetworkUses.Skills)
        {
            var names = IconBtn("info", "Show the names", () => UpdateView.ShowAsked(x, u.Hosts[0]));
            Grid.SetColumn(names, 1);
            sends = new Grid { ColumnDefinitions = new("*,Auto"), Children = { sends, names } };   // the text wraps, the button always shows
        }

        var last = u.AsksAgain
            ? Wrapped("asks again", WarningKey).With(t => ToolTip.SetTip(t, "You allowed this host before it was asked about more. Until you allow it again, it is not asked."))
            : Wrapped(u.LastCheck is { } at ? LimitsView.Ago(at) : "–", u.LastCheck == null ? Muted : Text);
        var sw = new ToggleSwitch { IsChecked = u.On, OnContent = "", OffContent = "" };
        Avalonia.Automation.AutomationProperties.SetName(sw, u.Name);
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
        if (!await Dialogs.Confirm(x.Owner, on == 1 ? "Turn it off?" : $"Turn all {on} off?",
            "No new request is made for limits, updates, benchmark scores, outages or web images, and alerts that need live limits stop. What was already downloaded stays, and so does your saved API key. " +
            "Turning on limits or the checks of apps and skills asks you again.", "Turn all off"))
        {
            return;
        }

        NetworkUses.TurnAllOff(x.S.Settings);
        SettingsStore.Save(x.S.Settings);
        x.S.Updates = UpdateReport.Empty;
        x.Refresh();
    }
}
