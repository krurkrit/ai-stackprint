// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>
/// Which plural form a whole number takes in a language (Unicode CLDR's cardinal rules, without its form for round millions). .NET has none, and the app runs without
/// culture data. A language that is not here is refused by <see cref="LanguageFile"/>: add its rule first. Right-to-left languages are left out on purpose (no layout for them yet).
/// </summary>
public static class PluralRules
{
    public const string One = "one", Few = "few", Many = "many", Other = "other";

    private sealed record Rule(string[] All, Func<int, string> Of);

    private static readonly Rule _none = new([Other], _ => Other);
    private static readonly Rule _one = new([One, Other], n => n == 1 ? One : Other);
    private static readonly Rule _zeroOne = new([One, Other], n => n is 0 or 1 ? One : Other);
    private static readonly Rule _east = new([One, Few, Many, Other], n => Ends(n, 1, 1) ? One : Ends(n, 2, 4) ? Few : Many);
    private static readonly Rule _polish = new([One, Few, Many, Other], n => n == 1 ? One : Ends(n, 2, 4) ? Few : Many);
    private static readonly Rule _czech = new([One, Few, Other], n => n == 1 ? One : n is >= 2 and <= 4 ? Few : Other);
    private static readonly Rule _south = new([One, Few, Other], n => Ends(n, 1, 1) ? One : Ends(n, 2, 4) ? Few : Other);
    private static readonly Rule _romanian = new([One, Few, Other], n => n == 1 ? One : n == 0 || n % 100 is >= 1 and <= 19 ? Few : Other);
    private static readonly Rule _lithuanian = new([One, Few, Other], n => n % 100 is >= 11 and <= 19 || n % 10 == 0 ? Other : n % 10 == 1 ? One : Few);

    private static readonly Dictionary<string, Rule> _rules = new(StringComparer.Ordinal)
    {
        ["pt-PT"] = _one,   // Brazil: 0 is singular; Portugal: only 1
        ["cs"] = _czech,
        ["sk"] = _czech,
        ["pl"] = _polish,
        ["ro"] = _romanian,
        ["lt"] = _lithuanian
    };

    static PluralRules()
    {
        Add(_none, "id", "ja", "km", "ko", "lo", "ms", "my", "th", "vi", "zh");
        Add(_one, "bg", "ca", "da", "de", "el", "en", "es", "et", "eu", "fi", "gl", "hu", "it", "nb", "nl", "nn", "sv", "ta", "te", "tr");
        Add(_zeroOne, "bn", "fr", "gu", "hi", "pt");
        Add(_east, "be", "ru", "uk");
        Add(_south, "bs", "hr", "sr");
    }

    private static void Add(Rule rule, params string[] languages)
    {
        foreach (var l in languages)
        {
            _rules[l] = rule;
        }
    }

    /// <summary>Every language with a rule, as in a file's locale.</summary>
    internal static IEnumerable<string> Known => _rules.Keys;

    /// <summary>The forms a language needs, or null when the app has no rule for it. <paramref name="locale"/> is "fr" or "fr-CA".</summary>
    public static IReadOnlyList<string>? Forms(string locale) => Find(locale)?.All;

    /// <summary>The form of <paramref name="n"/>; <see cref="Other"/> for a language without a rule.</summary>
    public static string Pick(string locale, long n) => Picker(locale)(n);

    /// <summary>As <see cref="Pick"/>, with the language looked up once.</summary>
    internal static Func<long, string> Picker(string locale)
    {
        var pick = (Find(locale) ?? _none).Of;
        return n => pick(Small(n));
    }

    /// <summary>The form stands for one number only, so its text may say it in words ("1 warning", "a warning") instead of <c>{count}</c>.</summary>
    internal static bool OneNumber(string locale, string form) => Enumerable.Range(0, 200).Count(n => Pick(locale, n) == form) == 1;

    private static Rule? Find(string locale) => _rules.TryGetValue(locale, out var r) || _rules.TryGetValue(locale.Split('-')[0], out r) ? r : null;

    /// <summary>The same last digits in a number small enough for the rules, and never one that is singular only by being small.</summary>
    private static int Small(long n) => Math.Abs(n % 1000) is var last && n is > -1000 and < 1000 ? (int)last : (int)last + 1000;

    private static bool Ends(int n, int from, int to) => n % 10 >= from && n % 10 <= to && (n % 100 < 11 || n % 100 > 14);
}
