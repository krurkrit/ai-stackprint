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
            return T.Get("limits.now");
        }

        return T.Get("limits.in", ("span", LimitNames.Span(left)), ("time", t.Date == DateTime.Today ? t.ToString("HH:mm") : T.Date(t, "date.weekdayTimeOnly")));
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
        var ok = await Dialogs.Confirm(x.Owner, T.Get("limits.consent.title", ("app", d.Name)),
            (d.AccountFolder is { } folder ? T.Get("limits.consent.readsIn", ("app", d.Name), ("folder", folder), ("host", p.Host)) : T.Get("limits.consent.reads", ("app", d.Name), ("host", p.Host))) + " " +
            T.Get("limits.consent.every", ("count", min)) + (p.AlsoAsks is { } also ? " " + T.Get("limits.consent.also", ("host", p.Host), ("what", also)) : "") +
            "\n\n" + T.Get("limits.consent.token") + "\n\n" +
            T.Get("limits.consent.endpoint"), T.Get("limits.consent.turnOn"));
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
                OnContent = T.Get("common.on"),
                OffContent = T.Get("common.off")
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
        return Section("top_speed", T.Get("limits.settings"), new StackPanel
        {
            Spacing = Space.L,
            Children =
        {
            Txt(T.Get("limits.settings.intro"), TextSize.Description, false, Muted),
            Row(Txt(T.Get("limits.settings.every"), TextSize.Body, false, Muted), every, Txt(T.Get("limits.settings.minutes"), TextSize.Description, false, Muted)),
            TraySettings.Switch(T.Get("limits.settings.account"), st.ShowAccount, on =>
            {
                st.ShowAccount = on;
                SettingsStore.Save(st);
            }, T.Get("limits.settings.account.text")),
            TraySettings.Switch(T.Get("limits.settings.outages"), st.CheckStatus, on =>
            {
                st.CheckStatus = on;
                SettingsStore.Save(st);
            }, T.Get("limits.settings.outages.text", ("hosts", string.Join(", ", ProviderStatus.Hosts.Values)))),
            Table.Build([new Col(T.Get("column.app"), "2*"), new Col(T.Get("limits.settings.asks"), "1.4*"), new Col(T.Get("limits.settings.live"), "1*")], rows, T.Get("limits.settings.none"))
        }
        });
    }
}
