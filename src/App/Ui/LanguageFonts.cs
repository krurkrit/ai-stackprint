// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Ui;

/// <summary>
/// The font of a language the default font (Inter) has no letters for. It has to come first: as a fallback each word becomes a run of its own, and Avalonia then ends lines
/// inside words even where the text says a line may end (U+200B; tried with Thai, `LanguageFontsTests`). These come with the system; one that is missing is skipped.
/// </summary>
internal static class LanguageFonts
{
    /// <summary>Font names, best first; empty when the default font is right.</summary>
    public static string For(string locale) => locale.Split('-')[0] switch
    {
        "th" => OperatingSystem.IsWindows() ? "Leelawadee UI" : OperatingSystem.IsMacOS() ? "Thonburi" : "Noto Sans Thai",
        _ => ""
    };
}
