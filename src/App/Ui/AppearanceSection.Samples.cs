// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>The preview beside each font row of Settings › Appearance: a line of text drawn with that row's family, size and weight as saved.</summary>
internal static partial class AppearanceSection
{
    private static Control RoleSample(string key) => key switch
    {
        _ when key == FontRoles.Emphasis => Txt("release-notes · user level", TextSize.Body, true),
        _ when key == FontRoles.Heading => Title("Skills in this project", TextSize.Body),
        _ when key == FontRoles.Menu => Txt("Dashboard · Apps · Skills").With(t =>
        {
            t.FontSize = Size(TextSize.Body * MenuScale);
            t.FontWeight = MenuWeight;
            if (MenuFont != null)
            {
                t.FontFamily = MenuFont;
            }
        }),
        _ when key == FontRoles.Log => Txt("08:41:07  tool_use  Edit  src/App.cs").With(t =>
        {
            t.FontFamily = Theme.Mono;
            t.FontSize = Theme.MonoSize;
            t.FontWeight = Theme.MonoWeight;
        }),
        _ => Txt("Skills that apply in this project")
    };
}
