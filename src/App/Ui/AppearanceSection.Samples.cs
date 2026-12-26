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
        _ when key == FontRoles.Name => Txt("release-notes", TextSize.Body, true),
        _ when key == FontRoles.CardTitle => Title(T.Get("appearance.sample.skills")),
        _ when key == FontRoles.PageTitle => PageTitle(T.Get("settings.page.appearance")),
        _ when key == FontRoles.Figure => Figure("1.2M"),
        _ when key == FontRoles.Description => Txt(T.Get("appearance.sample.lastScanned"), TextSize.Description),
        _ when key == FontRoles.TableHeader => Txt(T.Get("appearance.sample.lastUsed"), TextSize.TableHeader, true),
        _ when key == FontRoles.TableCell => Txt(T.Get("appearance.sample.daysAgo"), TextSize.TableCell),
        _ when key == FontRoles.Badge => Txt(T.Get("appearance.sample.project"), TextSize.Badge, true),
        _ when key == FontRoles.ChartLabel => Txt("30 days · 0 · 500", TextSize.ChartLabel),
        _ when key == FontRoles.MenuSection => Txt("APPS", TextSize.MenuSection),
        _ when key == FontRoles.Path => Txt("~/.claude/settings.json", TextSize.Path).With(t => t.FontFamily = PathFont),
        _ when key == FontRoles.MenuItem => Txt(T.Get("appearance.sample.dashboard")).With(t =>
        {
            t.FontSize = Size(TextSize.Body * MenuScale);
            t.FontWeight = MenuWeight;
            if (MenuFont != null)
            {
                t.FontFamily = MenuFont;
            }
        }),
        _ when key == FontRoles.Code => Txt("08:41:07  tool_use").With(t =>
        {
            t.FontFamily = Theme.Mono;
            t.FontSize = Theme.MonoSize;
            t.FontWeight = Theme.MonoWeight;
        }),
        _ => Txt(T.Get("appearance.sample.apply"))
    };
}
