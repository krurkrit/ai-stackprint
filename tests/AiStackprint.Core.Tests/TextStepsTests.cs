// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

public sealed class TextStepsTests
{
    private static readonly Dictionary<string, TextSizeRule> _none = [];

    [Theory]
    [InlineData("tiny", 14, 10)]
    [InlineData("small", 14, 12)]
    [InlineData("subtitle", 14, 16)]
    [InlineData("title", 14, 20)]
    [InlineData("page", 14, 24)]
    [InlineData("display", 14, 32)]
    [InlineData("page", 16, 27.4)]   // a bigger Body: the same ratio as before
    [InlineData("small", 12, 10.3)]
    public void A_step_with_no_rule_keeps_its_ratio_to_body(string key, double body, double expected) => Assert.Equal(expected, TextSteps.Resolve(key, _none, body));

    [Fact]
    public void Adjust_is_body_plus_the_offset_and_set_is_the_size_itself()
    {
        var rules = new Dictionary<string, TextSizeRule>
        {
            ["title"] = new() { Mode = FontMode.Adjust, Value = 6 },
            ["page"] = new() { Mode = FontMode.Set, Value = 28 },
            ["tiny"] = new() { Mode = FontMode.Link, Value = 99 },
        };

        Assert.Equal(20, TextSteps.Resolve("title", rules, 14));
        Assert.Equal(24, TextSteps.Resolve("title", rules, 18));   // follows Body
        Assert.Equal(28, TextSteps.Resolve("page", rules, 18));   // does not
        Assert.Equal(10, TextSteps.Resolve("tiny", rules, 14));   // a linked rule has no value of its own
    }

    [Fact]
    public void A_size_stays_between_the_smallest_and_the_largest()
    {
        var rules = new Dictionary<string, TextSizeRule>
        {
            ["tiny"] = new() { Mode = FontMode.Adjust, Value = -10 },
            ["display"] = new() { Mode = FontMode.Set, Value = 500 },
        };

        Assert.Equal(TextSteps.Min, TextSteps.Resolve("tiny", rules, 12));
        Assert.Equal(TextSteps.Max, TextSteps.Resolve("display", rules, 14));
    }

    [Fact]
    public void An_unknown_step_is_refused() => Assert.Throws<ArgumentException>(() => TextSteps.Resolve("huge", _none, 14));

    [Fact]
    public void Text_sizes_are_saved_only_when_set_and_read_back()
    {
        var dir = Directory.CreateTempSubdirectory("textsizes-").FullName;
        try
        {
            var file = Path.Combine(dir, "settings.json");
            var st = SettingsStore.Defaults();
            SettingsStore.Save(st, file);
            Assert.DoesNotContain("textSizes", File.ReadAllText(file), StringComparison.Ordinal);   // a default is not written

            st.TextSizes["page"] = new TextSizeRule { Mode = FontMode.Set, Value = 28 };
            st.TextSizes["title"] = new TextSizeRule { Mode = FontMode.Adjust, Value = 4 };
            SettingsStore.Save(st, file);
            var back = SettingsStore.Load(file);
            Assert.Equal(FontMode.Set, back.TextSizes["page"].Mode);
            Assert.Equal(28, back.TextSizes["page"].Value);
            Assert.Equal(FontMode.Adjust, back.TextSizes["title"].Mode);
            Assert.Equal(4, back.TextSizes["title"].Value);
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }
}
