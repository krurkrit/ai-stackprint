// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;
using Avalonia.Layout;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>Save a copy…: of English, to change its wording or to translate it, or of a downloaded language, to change its wording.</summary>
internal static partial class Dialogs
{
    /// <summary>The name of a copy of the downloaded language <paramref name="of"/>; null on cancel.</summary>
    internal static async Task<string?> LanguageCopyOfAsync(Window owner, string of)
    {
        Window? w = null;
        var name = new TextBox { Text = T.Get("language.copy.nameOf", ("name", of)) };
        Avalonia.Automation.AutomationProperties.SetName(name, T.Get("language.copy.nameLabel"));
        var go = Btn(T.Get("language.copy.go"), () => { if (!string.IsNullOrWhiteSpace(name.Text)) { w!.Close(true); } }, true);
        go.IsDefault = true;
        w = Shell(T.Get("language.copy.title", ("name", of)), new StackPanel
        {
            Spacing = Space.M,
            Children = { Txt(T.Get("language.copy.text", ("name", of)), TextSize.Description, false, Muted), Txt(T.Get("language.copy.nameLabel"), TextSize.Description, true), name }
        }, Btn(T.Get("common.cancel"), () => w!.Close(false)).With(b => b.IsCancel = true), go);
        return await w.ShowDialog<bool>(owner) ? name.Text.Trim() : null;
    }

    /// <summary>The name of the copy and the language to translate into; no language is English in the user's own words. Null on cancel.</summary>
    internal static async Task<(string Name, LanguageLocale? Into)?> LanguageCopyAsync(Window owner)
    {
        Window? w = null;
        var all = LanguageLocale.All;
        var offered = T.Get("language.copy.name");
        var name = new TextBox { Text = offered };
        Avalonia.Automation.AutomationProperties.SetName(name, T.Get("language.copy.nameLabel"));
        var into = new ComboBox
        {
            ItemsSource = all.Select(l => l.Name == l.EnglishName ? l.Name : $"{l.EnglishName} · {l.Name}").Prepend(T.Get("language.copy.english")).ToList(),
            SelectedIndex = 0,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
        Avalonia.Automation.AutomationProperties.SetName(into, T.Get("language.copy.into"));
        var about = Txt("", TextSize.Description, false, Muted);
        Explain();
        into.SelectionChanged += (_, _) =>
        {
            Explain();
            if (name.Text == offered)   // a name the user typed stays
            {
                offered = Picked()?.Name ?? T.Get("language.copy.name");
                name.Text = offered;
            }
        };
        var go = Btn(T.Get("language.copy.go"), () => { if (!string.IsNullOrWhiteSpace(name.Text)) { w!.Close(true); } }, true);
        go.IsDefault = true;
        w = Shell(T.Get("language.copy.title", ("name", "English")), new StackPanel
        {
            Spacing = Space.M,
            Children =
            {
                Txt(T.Get("language.copy.text", ("name", "English")), TextSize.Description, false, Muted),
                Txt(T.Get("language.copy.into"), TextSize.Description, true), into, about,
                Txt(T.Get("language.copy.nameLabel"), TextSize.Description, true), name
            }
        }, Btn(T.Get("common.cancel"), () => w!.Close(false)).With(b => b.IsCancel = true), go);
        return await w.ShowDialog<bool>(owner) ? ((name.Text ?? "").Trim(), Picked()) : null;

        LanguageLocale? Picked() => into.SelectedIndex > 0 ? all[into.SelectedIndex - 1] : null;

        void Explain() => about.Text = Picked() is { } l ? T.Get("language.copy.empty", ("name", l.EnglishName)) : T.Get("language.copy.full");
    }
}
