// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;
using AiStackprint.Ui;

using Avalonia;
using Avalonia.Headless.XUnit;
using Avalonia.Media;

using Xunit;

namespace AiStackprint.App.Tests;

public sealed class LanguageFontsTests : IDisposable
{
    // Where a Thai line may end: between these words
    private static readonly string _thai = string.Join('\u200b', "โปรเจกต์", "ทั้งหมด", "ใน", "รายการ", "เรียง", "ตาม", "ค่าใช้จ่าย", "โดย", "ประมาณ", "คลิก", "ที่", "โปรเจกต์", "เพื่อ", "เปิด", "หน้า");

    public void Dispose()
    {
        T.Use(null);
        Theme.Appearance(Application.Current!, SettingsStore.Defaults());
    }

    [AvaloniaFact]
    public void Another_language_shows_its_texts_and_English_comes_back()
    {
        T.Use(new("th", "ภาษาไทย", "Thai", [], new Dictionary<string, LanguageText> { ["projects.title"] = new("โปรเจกต์") }));
        Assert.Equal(("โปรเจกต์", "Find projects"), (T.Get("projects.title"), T.Get("projects.find")));
        T.Use(null);
        Assert.Equal("Projects", T.Get("projects.title"));
    }

    [AvaloniaFact]
    public void Only_a_language_that_needs_it_changes_the_default_font_and_a_chosen_font_stays_first()
    {
        Theme.Appearance(Application.Current!, SettingsStore.Defaults());
        Assert.Equal("Inter", Theme.Font.FamilyNames[0]);
        Thai();
        Assert.Equal(LanguageFonts.For("th"), Theme.Font.FamilyNames[0]);
        var s = SettingsStore.Defaults();
        new FontRuleSet(s.Fonts).SetName(FontRoles.Body, "Georgia");
        Theme.Appearance(Application.Current!, s);
        Assert.Equal("Georgia", Theme.Font.FamilyNames[0]);
    }

    [AvaloniaFact]
    public void Thai_lines_end_between_words()
    {
        Assert.SkipUnless(FontManager.Current.SystemFonts.Any(f => f.Name == LanguageFonts.For("th")), "The Thai font is not on this computer.");
        Thai();
        for (var width = 120; width <= 420; width += 20)
        {
            var t = W.Txt(_thai);
            t.FontFamily = Theme.Font;
            t.Measure(new Size(width, double.PositiveInfinity));
            Assert.All(t.TextLayout.TextLines.SkipLast(1), l => Assert.Equal('\u200b', _thai[l.FirstTextSourceIndex + l.Length - 1]));
        }
    }

    private static void Thai()
    {
        T.Use(new("th", "ภาษาไทย", "Thai", [], new Dictionary<string, LanguageText>()));
        Theme.Appearance(Application.Current!, SettingsStore.Defaults());
    }
}
