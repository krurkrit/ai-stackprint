// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>A language a translation can be started in, with its name in itself and in English (.NET has none: the app runs without culture data).</summary>
public sealed record LanguageLocale(string Locale, string Name, string EnglishName)
{
    /// <summary>By English name. Every language <see cref="PluralRules"/> knows is here; a file may name another region of one of them.</summary>
    public static IReadOnlyList<LanguageLocale> All { get; } =
    [
        new("bn", "বাংলা", "Bangla"),
        new("eu", "Euskara", "Basque"),
        new("be", "Беларуская", "Belarusian"),
        new("bs", "Bosanski", "Bosnian"),
        new("bg", "Български", "Bulgarian"),
        new("my", "မြန်မာ", "Burmese"),
        new("ca", "Català", "Catalan"),
        new("zh-Hans", "简体中文", "Chinese (Simplified)"),
        new("zh-Hant", "繁體中文", "Chinese (Traditional)"),
        new("hr", "Hrvatski", "Croatian"),
        new("cs", "Čeština", "Czech"),
        new("da", "Dansk", "Danish"),
        new("nl", "Nederlands", "Dutch"),
        new("en-GB", "English (UK)", "English (UK)"),
        new("et", "Eesti", "Estonian"),
        new("fi", "Suomi", "Finnish"),
        new("fr", "Français", "French"),
        new("fr-CA", "Français (Canada)", "French (Canada)"),
        new("gl", "Galego", "Galician"),
        new("de", "Deutsch", "German"),
        new("el", "Ελληνικά", "Greek"),
        new("gu", "ગુજરાતી", "Gujarati"),
        new("hi", "हिन्दी", "Hindi"),
        new("hu", "Magyar", "Hungarian"),
        new("id", "Bahasa Indonesia", "Indonesian"),
        new("it", "Italiano", "Italian"),
        new("ja", "日本語", "Japanese"),
        new("km", "ខ្មែរ", "Khmer"),
        new("ko", "한국어", "Korean"),
        new("lo", "ລາວ", "Lao"),
        new("lt", "Lietuvių", "Lithuanian"),
        new("ms", "Bahasa Melayu", "Malay"),
        new("nb", "Norsk bokmål", "Norwegian Bokmål"),
        new("nn", "Norsk nynorsk", "Norwegian Nynorsk"),
        new("pl", "Polski", "Polish"),
        new("pt-BR", "Português (Brasil)", "Portuguese (Brazil)"),
        new("pt-PT", "Português (Portugal)", "Portuguese (Portugal)"),
        new("ro", "Română", "Romanian"),
        new("ru", "Русский", "Russian"),
        new("sr", "Српски", "Serbian"),
        new("sk", "Slovenčina", "Slovak"),
        new("es", "Español", "Spanish"),
        new("es-419", "Español (Latinoamérica)", "Spanish (Latin America)"),
        new("sv", "Svenska", "Swedish"),
        new("ta", "தமிழ்", "Tamil"),
        new("te", "తెలుగు", "Telugu"),
        new("th", "ภาษาไทย", "Thai"),
        new("tr", "Türkçe", "Turkish"),
        new("uk", "Українська", "Ukrainian"),
        new("vi", "Tiếng Việt", "Vietnamese")
    ];
}
