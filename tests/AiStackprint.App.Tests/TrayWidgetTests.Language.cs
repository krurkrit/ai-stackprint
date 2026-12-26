// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;
using AiStackprint.Ui;

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;

using Xunit;

namespace AiStackprint.App.Tests;

/// <summary>The tray menu, the widget and the tray settings follow the language with no window open.</summary>
public sealed partial class TrayWidgetTests
{
    [AvaloniaFact]
    public void The_tray_menu_and_the_widget_change_with_the_language()
    {
        var h = Host(set: s => s.WidgetEnabled = true);
        h.OpenTraySettings();
        var widget = h.Widget;
        try
        {
            T.Use(OtherLanguageTests.Language());
            h.Relanguage(typing: true);
            Assert.Same(widget, h.Widget);   // only its rows
            h.Relanguage(typing: false);
            Dispatcher();
            Assert.NotSame(widget, h.Widget);
            Assert.Equal(OtherLanguageTests.Marked(EnglishTexts.All["widget.window"].Text.Form("other")), h.Widget!.Title);
            Assert.All(h.Tray!.CurrentMenu!.Items.Where(i => i is not NativeMenuItemSeparator).Cast<NativeMenuItem>(), i => Assert.StartsWith("⟦", i.Header, StringComparison.Ordinal));
            Assert.Null(h.SettingsWindow);
        }
        finally { T.Use(null); }
    }

    [AvaloniaFact]
    public void The_window_goes_to_the_tray_while_the_language_on_screen_is_typed()
    {
        OwnLanguages.Mine.Copy(EnglishTexts.File, "My Eng");
        var h = Host(set: s =>
        {
            s.WidgetEnabled = true;
            s.Language = "yours/my-eng";
        });
        try
        {
            h.Open(LanguageSection.Page + ":my-eng");
            var w = h.Main!;
            Ui.WaitUntil(() => w.GetVisualDescendants().OfType<TextBox>().Any(b => b.PlaceholderText == "Search texts"), 20000);
            w.GetVisualDescendants().OfType<TextBox>().First(b => b.PlaceholderText == "Search texts").Text = "tray.open";
            Dispatcher();
            w.GetVisualDescendants().OfType<TextBox>().First(b => Avalonia.Automation.AutomationProperties.GetName(b) == "tray.open other").Text = "Open it";
            var widget = h.Widget;
            w.CloseByUser();
            Dispatcher();
            Assert.True(w.InTray);
            Assert.Equal("Open it", ((NativeMenuItem)h.Tray!.CurrentMenu!.Items[0]).Header);
            Assert.NotNull(h.Widget);
            Assert.NotSame(widget, h.Widget);
            h.Open(null);
            Dispatcher();
            Assert.False(w.InTray);
        }
        finally { T.Use(null); }
    }

    /// <summary>The widget has its own theme and size: Thai in it, written when screenshots are asked for.</summary>
    [AvaloniaFact]
    public void The_widget_shows_thai()
    {
        var h = Host(set: s => s.WidgetEnabled = true);
        try
        {
            string[] ids = ["widget.window", "widget.title", "limits.window.weekly", "window.weekly"];
            var texts = EnglishTexts.All.Where(t => ids.Contains(t.Key) || t.Key.StartsWith("widget.", StringComparison.Ordinal)).ToDictionary(t => t.Key, t => new LanguageText(t.Value.Text.Forms.Where(f => f.Key == "other").ToDictionary(f => f.Key, f => "เต็ม\u200bใน " + f.Value)));
            T.Use(new LanguageFile("th", "ภาษาไทย", "Thai", [], texts));
            Theme.Appearance(Avalonia.Application.Current!, h.S.Settings);
            h.Relanguage(typing: false);
            Dispatcher();
            Assert.Contains(Ui.Texts(h.Widget!), t => t.StartsWith("เต็ม", StringComparison.Ordinal));
            if (_out != null)
            {
                Directory.CreateDirectory(_out);
                Ui.SaveFrame(h.Widget!, Path.Combine(_out, "widget-thai.png"));
            }
        }
        finally
        {
            T.Use(null);
            Theme.Appearance(Avalonia.Application.Current!, SettingsStore.Defaults());
        }
    }
}
