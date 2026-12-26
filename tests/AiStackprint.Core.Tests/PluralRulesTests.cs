// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

public sealed class PluralRulesTests
{
    [Theory]
    [InlineData("en", "0:other 1:one 2:other 1001:other 1000001:other")]
    [InlineData("th", "0:other 1:other 5:other")]
    [InlineData("fr", "0:one 1:one 2:other 1000:other")]
    [InlineData("fr-CA", "0:one 1:one 2:other")]
    [InlineData("pt-BR", "0:one 1:one 2:other")]
    [InlineData("pt-PT", "0:other 1:one 2:other")]
    [InlineData("zh-Hans", "1:other")]
    [InlineData("ru", "0:many 1:one 2:few 5:many 11:many 12:many 21:one 22:few 111:many 1001:one 1011:many")]
    [InlineData("pl", "1:one 2:few 5:many 12:many 21:many 22:few 1001:many")]
    [InlineData("cs", "0:other 1:one 3:few 5:other 1002:other")]
    [InlineData("hr", "1:one 11:other 21:one 23:few 13:other")]
    [InlineData("ro", "0:few 1:one 19:few 20:other 101:few 1001:few")]
    [InlineData("lt", "1:one 2:few 10:other 11:other 21:one 29:few")]
    public void Each_number_takes_its_form(string locale, string expected) =>
        Assert.Equal(expected, string.Join(' ', expected.Split(' ').Select(p => long.Parse(p.Split(':')[0])).Select(n => $"{n}:{PluralRules.Pick(locale, n)}")));

    [Fact]
    public void Every_form_picked_is_one_the_language_is_asked_for() =>
        Assert.All(new[] { "en", "th", "fr", "ru", "pl", "cs", "hr", "ro", "lt" }, l => Assert.All(Enumerable.Range(0, 1200), n => Assert.Contains(PluralRules.Pick(l, n), PluralRules.Forms(l)!)));

    [Theory]
    [InlineData("ar")]
    [InlineData("he")]
    [InlineData("xx")]
    public void A_language_without_a_rule_is_not_supported(string locale) => Assert.Null(PluralRules.Forms(locale));
}
