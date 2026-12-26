// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

public class ImportLabelsTests
{
    [Theory]
    [InlineData("theme", "Theme")]
    [InlineData("checkUpdates", "Check for updates")]
    [InlineData("autoUpdate", "Update automatically")]
    [InlineData("logLineNumbers", "Log line numbers")]
    [InlineData("fromALaterVersion", "From a later version")]   // not listed: split into words
    [InlineData("usageArchiveDays", "Keep usage counts for (days)")]
    public void Settings_read_as_the_app_words_them(string key, string label) => Assert.Equal(label, ImportLabels.Setting(key).English);

    [Theory]
    [InlineData("price.input", "Input price")]
    [InlineData("price.cacheRead", "Cache read price")]
    [InlineData("contextWindow", "Context window")]
    [InlineData("retires", "Retires")]
    public void Model_values_read_as_the_app_words_them(string path, string label) => Assert.Equal(label, ImportLabels.Model(path).English);

    [Fact]
    public void Every_setting_has_a_name_that_can_be_translated() =>
        Assert.All(SettingsStore.DefaultJson().Select(s => s.Key).Where(k => k != "version"), k => Assert.Equal("setting." + k, ImportLabels.Setting(k).Id));

    [Fact]
    public void A_model_change_keeps_the_model_and_names_the_value()
    {
        Assert.Equal("claude-opus-5-5 · Input price", ImportLabels.ModelChange("claude-opus-5-5 · price.input").English);
        Assert.Equal("no-separator", ImportLabels.ModelChange("no-separator").English);
    }
}
