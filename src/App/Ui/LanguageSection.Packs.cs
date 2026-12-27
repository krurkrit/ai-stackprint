// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>The languages of this project (<see cref="LanguagePacks"/>): Download, Update, Save a copy…, the check for updates and its switch. What runs is in <see cref="AppState.Languages"/>.</summary>
internal static partial class LanguageSection
{
    internal const string HelpUrl = "https://github.com/krurkrit/ai-stackprint/tree/main/languages";

    private static TableRow Pack(Ctx x, LanguagePack p, string current)
    {
        var state = x.S.Languages;
        var about = p.Error is { } broken ? T.Get(broken) : p.EnglishName;
        Control name = p.Ready ? Pick(x, p.Id, current, p.Name, about, newer: p.Newer) : Name(p.Name, about, aboutKey: p.Error == null ? Muted : WarningKey).With(n => n.Margin = new Thickness(Widths.RadioText, 0, 0, 0));   // in line with the names beside a radio button
        if (state.Failed.TryGetValue(p.Id, out var why) && !state.Downloading.Contains(p.Id))
        {
            name = new StackPanel { Spacing = Space.XXS, Children = { name, Problem(p.Path == null ? T.Get("language.download.failed", ("why", T.Get(why))) : T.Get("language.update.failed", ("why", T.Get(why)))).With(e => e.Margin = new Thickness(Widths.RadioText, 0, 0, 0)) } };
        }

        var updated = p.Offered is { } o ? T.Date(o.Date.ToDateTime(TimeOnly.MinValue), o.Date.Year == DateTime.Now.Year ? "date.day" : "date.dayYear") : "–";
        return new([name, p.Error == null ? Percent((double)p.Usable / EnglishTexts.All.Count) : new Border(), Txt(updated, TextSize.TableCell), Buttons(x, p)]);
    }

    private static Control Buttons(Ctx x, LanguagePack p)
    {
        if (x.S.Languages.Downloading.Contains(p.Id))
        {
            return Busy.Loading(T.Get("language.downloading"), IconSize.S);
        }

        var row = new List<Control>();
        if (p.Newer)
        {
            row.Add(Btn(T.Get("update.button"), () => Fire.Forget(DownloadAsync(x, p.Id)), true, "arrow_sync"));
        }
        else if (!p.Ready && p.Offered != null)
        {
            row.Add(Btn(T.Get("language.download"), () => Fire.Forget(DownloadAsync(x, p.Id))));
        }

        if (p.Ready)
        {
            row.Add(Btn(T.Get("language.copy"), () => Fire.Forget(CopyPackAsync(x, p)), false, "copy"));
        }

        if (p.Path != null)
        {
            row.Add(IconBtn("delete", T.Get("language.remove"), () => Fire.Forget(RemovePackAsync(x, p))));
        }

        return Row([.. row]);
    }

    /// <summary>The switch of the daily check, Check now with what it found, and where to help.</summary>
    private static StackPanel Checks(Ctx x)
    {
        var st = x.S.Settings;
        var daily = new ToggleSwitch { IsChecked = st.CheckLanguages };
        daily.IsCheckedChanged += (_, _) =>
        {
            st.CheckLanguages = daily.IsChecked == true;
            SettingsStore.Save(st);
            Fire.Forget(StartupAsync(x));
        };
        var state = x.S.Languages;
        var now = Btn(T.Get("update.checkNow"), () => Fire.Forget(CheckAsync(x)), false, "arrow_sync");
        now.IsEnabled = !state.Checking;
        Control found = state.Checking ? Busy.Loading(T.Get("common.checking"), IconSize.S)
            : state.Checked is { Error: { } why } ? Row(Problem(T.Get(why)), Btn(T.Get("common.retry"), () => Fire.Forget(CheckAsync(x)), false, "arrow_sync"))
            : state.Checked != null ? Txt(state.Updates.Count == 0 ? T.Get("language.list.current") : T.Get("language.list.updates", ("count", state.Updates.Count)), TextSize.Description, false, Muted)
            : x.S.State.LanguagesCheckedUtc is { } at ? Txt(T.Get("dashboard.updates.checked", ("date", T.Date(at.ToLocalTime(), "date.sortable"))), TextSize.Description, false, Muted)
            : new Border();
        return new StackPanel
        {
            Spacing = Space.L,
            Children =
            {
                TraySettings.Labeled(daily, T.Get("language.daily"), T.Get("language.daily.text", ("host", UpdateCheck.Host))),
                Row(now, found),
                Txt(T.Get("language.about"), TextSize.Description, false, Muted),
                Row(Btn(T.Get("language.help"), () => Fire.Forget(x.Owner.Launcher.LaunchUriAsync(new Uri(HelpUrl))), false, "open"))
            }
        };
    }

    private static Control Problem(string text) =>
        Row(Icon("warning", IconSize.S).Themed(Avalonia.Controls.Documents.TextElement.ForegroundProperty, WarningMark), Txt(text, TextSize.Description, false, Muted));

    /// <summary>After the first scan, and when the switch changes: finds the languages with an update, and reads the list when the daily check is on and due.</summary>
    public static async Task StartupAsync(Ctx x)
    {
        await FindUpdatesAsync(x);
        if (x.S.Languages.Updates.Count > 0)
        {
            x.LanguagesChanged();
        }

        if (x.S.Settings.CheckLanguages && UpdateCheck.Due(x.S.State.LanguagesCheckedUtc, DateTime.UtcNow))
        {
            await CheckAsync(x);
        }
    }

    internal static async Task CheckAsync(Ctx x)
    {
        var state = x.S.Languages;
        if (state.Checking)
        {
            return;
        }

        state.Checking = true;
        x.LanguagesChanged();
        try
        {
            state.Checked = await LanguageUpdate.CheckAsync(LanguagePacks.Mine, x.S.State.LanguagesEtag);
            Remember(x, state.Checked);
            await FindUpdatesAsync(x);
        }
        finally { state.Checking = false; }

        x.LanguagesChanged();
    }

    /// <summary>Downloads or updates one language. The one on screen shows its new texts at once.</summary>
    internal static async Task DownloadAsync(Ctx x, string id)
    {
        var state = x.S.Languages;
        if (!state.Downloading.Add(id))
        {
            return;
        }

        state.Failed.Remove(id);
        x.LanguagesChanged();
        LanguageResult r;
        try
        {
            r = await LanguageUpdate.DownloadAsync(LanguagePacks.Mine, id, x.S.State.LanguagesEtag);
            Remember(x, r);
            await FindUpdatesAsync(x);
        }
        finally { state.Downloading.Remove(id); }

        if (r.Error is { } why)
        {
            state.Failed[id] = why;
        }
        else if (x.S.Settings.Language == id)
        {
            x.Relanguage(false);
            return;
        }

        x.LanguagesChanged();
    }

    private static void Remember(Ctx x, LanguageResult r)
    {
        x.S.State.LanguagesCheckedUtc = DateTime.UtcNow;
        if (r.ListRead)
        {
            x.S.State.LanguagesEtag = r.Etag;
        }

        StateStore.Save(x.S.State);
    }

    private static async Task FindUpdatesAsync(Ctx x) => x.S.Languages.Updates = await Task.Run(LanguagePacks.Mine.Updates);

    private static async Task CopyPackAsync(Ctx x, LanguagePack p)
    {
        if (await Dialogs.LanguageCopyOfAsync(x.Owner, p.Name) is not { } name || LanguagePacks.Mine.Find(p.Id) is not { } file)
        {
            return;
        }

        try
        {
            var own = OwnLanguages.Mine.Copy(file, name);
            x.Go($"{Page}:{own.Id}");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { await Dialogs.Message(x.Owner, T.Get("language.copy.failed"), T.Error(e), warn: true); }
    }

    private static async Task RemovePackAsync(Ctx x, LanguagePack p)
    {
        if (!await Dialogs.Confirm(x.Owner, T.Get("language.remove.title", ("name", p.Name)), T.Get("language.remove.text"), T.Get("language.remove"), danger: true))
        {
            return;
        }

        try
        {
            var to = LanguagePacks.Mine.Remove(p.Id, DateTime.Now);
            x.S.Languages.Failed.Remove(p.Id);
            await FindUpdatesAsync(x);
            Toast.Show(T.Get("language.removed", ("name", p.Name), ("path", to)), "info", 6);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Toast.Show(T.Get("language.remove.failed", ("error", T.Error(e))), "warning", 8); }

        if (x.S.Settings.Language == p.Id && LanguagePacks.Mine.Find(p.Id) == null)
        {
            Use(x, OwnLanguages.English);
            return;
        }

        x.LanguagesChanged();
    }
}
