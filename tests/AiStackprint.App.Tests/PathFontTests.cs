// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;
using AiStackprint.Ui;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;

using Xunit;

namespace AiStackprint.App.Tests;

/// <summary>Paths in the views follow the Path font setting, not the font of logs and code.</summary>
public class PathFontTests
{
    [AvaloniaFact]
    public void A_path_cell_takes_the_Path_font()
    {
        var settings = SettingsStore.Defaults();
        settings.Fonts[FontRoles.Path].Family = new() { Mode = Models.FontMode.Set, Value = "Inter" };
        try
        {
            Theme.Appearance(Application.Current!, settings);
            var cell = Assert.IsType<TextBlock>(ItemBrowser.PathCell(Path.Combine("a", "b.md")));
            Assert.StartsWith("Inter", cell.FontFamily.Name, StringComparison.Ordinal);
            Assert.NotEqual(Theme.Mono, cell.FontFamily);
        }
        finally
        {
            Theme.Appearance(Application.Current!, SettingsStore.Defaults());
        }
    }
}
