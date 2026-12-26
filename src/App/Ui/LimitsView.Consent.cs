// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;
using Avalonia.Controls;
using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

internal static partial class LimitsView
{
    private static string Reset(DateTime t)
    {
        var left = t - DateTime.Now;
        if (left <= TimeSpan.Zero)
        {
            return "now";
        }

        var span = left.TotalHours >= 24 ? $"{(int)left.TotalDays} d {left.Hours} h" : left.TotalHours >= 1 ? $"{(int)left.TotalHours} h {left.Minutes} min" : $"{Math.Max(1, left.Minutes)} min";
        return $"in {span} ({(t.Date == DateTime.Today ? t.ToString("HH:mm") : t.ToString("ddd HH:mm"))})";
    }

    public static string Ago(DateTime utc)
    {
        var s = (DateTime.UtcNow - utc).TotalSeconds;
        return s < 60 ? T.Get("time.secondsAgo", ("count", Math.Max(1, (int)s))) : s < 3600 ? T.Get("time.minutesAgo", ("count", (int)(s / 60))) : T.Get("time.hoursAgo", ("count", (int)(s / 3600)));
    }

    /// <summary>Explains what turning on live limits does, then turns it on for this app.</summary>
    public static void Consent(Ctx x, AppDefinition d) => Fire.Forget(ConsentAsync(x, d));

    private static async Task ConsentAsync(Ctx x, AppDefinition d)
    {
        var p = LimitProviders.Find(d.Limits)!;
        var min = (int)x.Limits.Interval.TotalMinutes;
        var ok = await Dialogs.Confirm(x.Owner, $"Live limits for {d.Name}",
            $"To show your plan and limits, AI Stackprint reads the sign-in {d.Name} saved {(d.AccountFolder is { } folder ? "in " + folder : "on this computer")} and sends it only to {p.Host}, as {d.Name} itself does, " +
            $"at most once every {min} minute{(min == 1 ? "" : "s")}." + (p.AlsoAsks is { } also ? $" In the same refresh it also asks {p.Host} for {also}, read only." : "") +
            "\n\nThe token stays in memory; it is never shown, saved or logged, and never renewed by this app.\n\n" +
            "This endpoint is not documented by the provider and may stop working, and using it from another app may be against the provider's terms.", "Turn on");
        if (!ok)
        {
            return;
        }

        if (!x.S.Settings.LimitsEnabled.Contains(d.Id))
        {
            x.S.Settings.LimitsEnabled.Add(d.Id);
        }

        SettingsStore.Save(x.S.Settings);
        x.Limits.Request(d, x.S.Projects, force: true);
        x.Refresh();
    }

    /// <summary>Settings › Usage limits: refresh interval and one switch per app (the tray and alerts are in Settings › Tray).</summary>
    public static Control Settings(Ctx x)
    {
        var st = x.S.Settings;
        var every = W.Stepper(new NumericUpDown
        {
            Minimum = 1,
            Maximum = 60,
            Increment = 1,
            FormatString = "0",
            Value = Math.Clamp(st.LimitsRefreshMinutes, 1, 60)
        }, "00");
        every.ValueChanged += (_, e) =>
        {
            if (e.NewValue is { } v)
            {
                st.LimitsRefreshMinutes = (int)Math.Clamp(Math.Round(v), 1, 60);
                SettingsStore.Save(st);
            }
        };
        var rows = x.S.LimitDefs.Where(Has).OrderBy(d => d.Name).Select(d =>
        {
            var sw = new ToggleSwitch
            {
                IsChecked = st.LimitsEnabled.Contains(d.Id),
                OnContent = "On",
                OffContent = "Off"
            };
            sw.IsCheckedChanged += (_, _) =>
            {
                if (sw.IsChecked == true && !st.LimitsEnabled.Contains(d.Id))
                {
                    sw.IsChecked = false;
                    Consent(x, d);
                    return;
                }
                if (sw.IsChecked != true)
                {
                    st.LimitsEnabled.Remove(d.Id);
                    SettingsStore.Save(st);
                }
            };
            return new TableRow([AppName(d.Logo, d.Category, d.Name), Txt(LimitProviders.Find(d.Limits)!.Host, TextSize.TableCell, false, Muted), sw]);
        });
        return Section("top_speed", "Usage limits", new StackPanel
        {
            Spacing = Space.L,
            Children =
        {
            Txt("Plan and limits using each app's sign-in, asked from its provider. Off until you turn it on per app. Codex limits also come from its log, with no call.", TextSize.Description, false, Muted),
            Row(Txt("Refresh every", TextSize.Body, false, Muted), every, Txt("minutes (at least 1); pages show the last reading in between", TextSize.Description, false, Muted)),
            TraySettings.Switch("Show the signed-in account", st.ShowAccount, on =>
            {
                st.ShowAccount = on;
                SettingsStore.Save(st);
            }, "Its email, on an app's limits card. Turn off before sharing your screen."),
            TraySettings.Switch("Show provider outages", st.CheckStatus, on =>
            {
                st.CheckStatus = on;
                SettingsStore.Save(st);
            }, $"Asks {string.Join(", ", ProviderStatus.Hosts.Values)}, at most every 5 minutes while a limits card shows. Nothing about you is sent."),
            Table.Build([new Col("App", "2*"), new Col("Asks", "1.4*"), new Col("Live limits", "1*")], rows, "No installed app shows its plan and limits.")
        }
        });
    }
}
