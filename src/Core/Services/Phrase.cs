// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;
using System.Text.Json.Serialization;

namespace AiStackprint.Services;

/// <summary>
/// A text made in Core: its id in <c>default/strings.json</c> and the values that go in it. It becomes words when it is shown (<c>T.Get(phrase)</c>), so it is always in the
/// language on screen, also when it was saved or made before the language changed. <see cref="English"/> is for logs, exports and records, which stay English.
/// A value is a text of the user's or of a file, a whole number or another phrase; two phrases with the same id and values are equal.
/// </summary>
[JsonConverter(typeof(PhraseJson))]
public sealed class Phrase : IEquatable<Phrase>
{
    /// <summary>Not ids: a text that is not the app's own (an error of the system, a name), and phrases one after the other.</summary>
    internal const string RawId = "", ListId = ",", SentencesId = " ", DotsId = "·", ReasonsId = ";", LinesId = "\n", DateId = "@";

    private const string DateForm = "yyyy-MM-ddTHH:mm:ss";

    private static readonly Texts _english = new(null);

    private readonly (string Name, object Value)[] _values;

    private Phrase(string id, (string, object)[] values) => (Id, _values) = (id, values);

    public string Id { get; }

    public IReadOnlyList<(string Name, object Value)> Values => _values;

    public string English => In(_english);

    public static Phrase Of(string id, params ReadOnlySpan<(string Name, object Value)> values)
    {
        var all = values.ToArray();
        for (var i = 0; i < all.Length; i++)
        {
            all[i].Value = all[i].Value is int n ? (long)n : all[i].Value;   // as it comes back from a file
        }

        return new(id, all);
    }

    /// <summary>A text that is not translated: an error of the system, a name.</summary>
    public static Phrase Raw(string text) => new(RawId, [("", text)]);

    /// <summary>"a, b, c"; with <paramref name="max"/>, "a, b and 3 more".</summary>
    public static Phrase List(IEnumerable<object> items, int max = int.MaxValue)
    {
        var all = items.ToList();
        var shown = new Phrase(ListId, [.. all.Take(max).Select(v => ("", v))]);
        return all.Count > max ? Of("common.andMore", ("list", shown), ("count", all.Count - max)) : shown;
    }

    /// <summary>Whole sentences one after the other; a null is left out.</summary>
    public static Phrase Sentences(params ReadOnlySpan<Phrase?> all) => Parts(SentencesId, all);

    /// <summary>Notes with a dot between ("from plugin x · switched off"); a null is left out.</summary>
    public static Phrase Dots(params ReadOnlySpan<Phrase?> all) => Parts(DotsId, all);

    /// <summary>"a; b".</summary>
    public static Phrase Reasons(params ReadOnlySpan<Phrase?> all) => Parts(ReasonsId, all);

    /// <summary>One under the other.</summary>
    public static Phrase Lines(params ReadOnlySpan<Phrase?> all) => Parts(LinesId, all);

    /// <summary>A date in the pattern with this id (<c>date.day</c>), with the language's month and day names.</summary>
    public static Phrase Date(DateTime at, string patternId) => new(DateId, [("", patternId), ("", at.ToString(DateForm, CultureInfo.InvariantCulture))]);

    private static Phrase Parts(string id, ReadOnlySpan<Phrase?> all)
    {
        var said = new List<(string, object)>();
        foreach (var p in all)
        {
            if (p != null)
            {
                said.Add(("", p));
            }
        }

        return new(id, [.. said]);
    }

    /// <summary>A level's name ("User").</summary>
    public static Phrase Level(string level) => level switch
    {
        "System" => Of("level.system"),
        "Local" => Of("level.local"),
        "Project" => Of("level.project"),
        "User" => Of("level.user"),
        _ => Raw(level)
    };

    /// <summary>It is the text with this id, or has it among its values.</summary>
    public bool Says(string id) => Id == id || _values.Any(v => v.Value is Phrase p && p.Says(id));

    /// <summary>In the language of <paramref name="texts"/>.</summary>
    public string In(Texts texts) => Id switch
    {
        RawId => (string)_values[0].Value,
        ListId => Join(", ", texts),
        SentencesId => Join(" ", texts),
        DotsId => Join(" · ", texts),
        ReasonsId => Join("; ", texts),
        LinesId => Join("\n", texts),
        DateId => texts.Date(DateTime.ParseExact((string)_values[1].Value, DateForm, CultureInfo.InvariantCulture), (string)_values[0].Value),
        _ => texts.Get(Id, _values)
    };

    private string Join(string between, Texts texts) => string.Join(between, _values.Select(v => v.Value is Phrase p ? p.In(texts) : v.Value));

    internal static Phrase FromFile(string id, (string, object)[] values) => new(id, values);

    public bool Equals(Phrase? other) => other != null && Id == other.Id && _values.AsSpan().SequenceEqual(other._values);

    public override bool Equals(object? obj) => Equals(obj as Phrase);

    public override int GetHashCode()
    {
        var h = new HashCode();
        h.Add(Id);
        foreach (var v in _values)
        {
            h.Add(v);
        }

        return h.ToHashCode();
    }

    public override string ToString() => English;
}
