// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

public sealed class TextsTests
{
    private static readonly Dictionary<string, EnglishText> _english = new()
    {
        ["title"] = new(new("Projects"), null, false),
        ["of"] = new(new("{a} of {b}"), null, false),
        ["warnings"] = new(new(new Dictionary<string, string> { ["one"] = "1 warning", ["other"] = "{count} warnings" }), null, false)
    };

    private static LanguageFile Language(string locale, params (string Id, LanguageText Text)[] strings) => new(locale, locale, locale, [], strings.ToDictionary(s => s.Id, s => s.Text));

    private static LanguageText Forms(params (string Form, string Text)[] forms) => new(forms.ToDictionary(f => f.Form, f => f.Text));

    [Fact]
    public void English_shows_without_a_language()
    {
        var t = new Texts(null, _english);
        Assert.Equal("Projects", t.Get("title"));
        Assert.Equal("1 warning", t.Get("warnings", ("count", 1)));
        Assert.Equal("1,200 warnings", t.Get("warnings", ("count", 1200)));
        Assert.Equal("no.such.id", t.Get("no.such.id"));
    }

    [Fact]
    public void A_text_the_language_does_not_have_shows_in_English_with_the_English_plural()
    {
        var t = new Texts(Language("th", ("title", new("โปรเจกต์"))), _english);
        Assert.Equal("โปรเจกต์", t.Get("title"));
        Assert.Equal("1 warning", t.Get("warnings", ("count", 1)));   // Thai has one form; the English text still has two
    }

    [Fact]
    public void The_language_picks_its_own_plural_form()
    {
        var t = new Texts(Language("ru", ("warnings", Forms(("one", "{count} a"), ("few", "{count} b"), ("many", "{count} c"), ("other", "{count} d")))), _english);
        Assert.Equal("21 a, 3 b, 11 c", $"{t.Get("warnings", ("count", 21))}, {t.Get("warnings", ("count", 3))}, {t.Get("warnings", ("count", 11))}");
    }

    [Fact]
    public void Placeholders_can_change_places_and_a_value_is_never_read_as_a_placeholder()
    {
        var t = new Texts(Language("th", ("of", new("{b}: {a}"))), _english);
        Assert.Equal("{a}: {b}", t.Get("of", ("a", "{b}"), ("b", "{a}")));
    }

    [Theory]
    [InlineData("th", "title", "{x}", "{x} is not in the English")]
    [InlineData("th", "title", " ", "empty")]
    [InlineData("th", "title", "https://example.org", "link")]
    [InlineData("th", "of", "{a}", "{b} is missing")]
    [InlineData("th", "warnings", "many", "{count} is missing")]
    [InlineData("fr", "warnings", "{count} x", "\"one\" is missing")]
    [InlineData("th", "gone", "x", "no text with this id")]
    public void A_text_that_does_not_fit_is_reported_and_English_shows(string locale, string id, string text, string why)
    {
        var file = Language(locale, (id, new(text)));
        Assert.Contains(why, Assert.Single(LanguageChecks.Run(file, _english)).Why.English, StringComparison.Ordinal);
        Assert.Equal(new Texts(null, _english).Get(id, ("count", 5)), new Texts(file, _english).Get(id, ("count", 5)));
    }

    [Fact]
    public void A_form_may_leave_the_number_out_only_when_it_stands_for_one_number()
    {
        Assert.Empty(LanguageChecks.Run(Language("de", ("warnings", Forms(("one", "eine Warnung"), ("other", "{count} Warnungen")))), _english));
        Assert.Single(LanguageChecks.Run(Language("fr", ("warnings", Forms(("one", "un avertissement"), ("other", "{count} avertissements")))), _english));   // also 0
    }

    [Fact]
    public void Forms_the_language_or_the_English_does_not_have_are_reported()
    {
        Assert.Single(LanguageChecks.Run(Language("th", ("warnings", Forms(("one", "{count}"), ("other", "{count}")))), _english));
        Assert.Single(LanguageChecks.Run(Language("de", ("title", Forms(("one", "x"), ("other", "y")))), _english));
    }

    /// <summary>The built-in English follows the rules it sets for the others.</summary>
    [Fact]
    public void The_built_in_English_is_sound()
    {
        var all = EnglishTexts.All;
        Assert.NotEmpty(all);
        var file = Language("en", [.. all.Select(e => (e.Key, e.Value.Text))]);
        Assert.Empty(LanguageChecks.Run(file, all));
        Assert.All(all.Keys, id => Assert.Matches("^[a-z][A-Za-z0-9]*(\\.[a-z][A-Za-z0-9]*)+$", id));
        Assert.Equal("A git branch", all["projects.column.branch"].Note);
    }

    [Fact]
    public void A_rule_that_came_with_the_app_has_a_name_that_can_be_translated_until_it_is_renamed()
    {
        Assert.All(SettingsStore.Defaults().AlertRules, r => Assert.NotEqual(Phrase.Raw(r.Name), AlertRules.Named(r)));
        var mine = SettingsStore.Defaults().AlertRules[0];
        mine.Name = "Mine";
        Assert.Equal(Phrase.Raw("Mine"), AlertRules.Named(mine));
        mine.Name = "";
        Assert.Null(AlertRules.Named(mine));
    }
}
