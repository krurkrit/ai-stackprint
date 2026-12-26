// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Ui;

/// <summary>
/// The font of a language the default font (Inter) has no letters for. It has to come first: as a fallback each word becomes a run of its own, and Avalonia then ends lines
/// inside words even where the text says a line may end (U+200B; tried with Thai, `LanguageFontsTests`). These come with the system; one that is missing is skipped.
/// </summary>
internal static class LanguageFonts
{
    /// <summary>The font's name; empty when the default font is right. Chinese has two: a Traditional font draws Simplified text with its commas and full stops in the middle of the line, and the other way round.</summary>
    public static string For(string locale) => locale.Split('-') switch
    {
        ["th", ..] => Of("Leelawadee UI", "Thonburi", "Noto Sans Thai"),
        ["zh", "Hant" or "TW" or "HK" or "MO", ..] => Of("Microsoft JhengHei UI", "PingFang TC", "Noto Sans CJK TC"),
        ["zh", ..] => Of("Microsoft YaHei UI", "PingFang SC", "Noto Sans CJK SC"),
        ["ja", ..] => Of("Yu Gothic UI", "Hiragino Sans", "Noto Sans CJK JP"),
        ["ko", ..] => Of("Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR"),
        ["hi", ..] => Of("Nirmala UI", "Kohinoor Devanagari", "Noto Sans Devanagari"),
        _ => ""
    };

    private static string Of(string windows, string mac, string linux) => OperatingSystem.IsWindows() ? windows : OperatingSystem.IsMacOS() ? mac : linux;
}
