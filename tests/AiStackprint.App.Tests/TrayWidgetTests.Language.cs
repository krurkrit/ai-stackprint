// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;
using AiStackprint.Ui;

using Avalonia.Controls;
using Avalonia.Headless.XUnit;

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
}
