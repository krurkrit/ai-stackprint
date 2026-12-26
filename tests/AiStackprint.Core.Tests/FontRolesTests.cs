// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

/// <summary>The font roles named for where they are used (Page title, Card title, Figure, Description, Chart label...): their defaults keep the old type scale, and their limits let them reach it.</summary>
public class FontRolesTests
{
    private static FontRuleSet Defaults() => new(SettingsStore.Defaults().Fonts);

    [Fact]
    public void With_the_default_settings_every_role_has_the_size_the_type_scale_always_had()
    {
        var f = Defaults();
        Assert.Equal([16.0, 24.0, 24.0, 12.0, 10.0], new[] { FontRoles.CardTitle, FontRoles.PageTitle, FontRoles.Figure, FontRoles.Description, FontRoles.ChartLabel }.Select(k => f.Resolve(k).Size));
        Assert.Equal(14, f.Resolve(FontRoles.Name).Size);
    }

    [Fact]
    public void Page_title_and_Numbers_follow_the_weight_and_family_of_Headings_and_Notes_and_Fine_print_follow_Body()
    {
        var f = Defaults();
        Assert.Equal(f.Resolve(FontRoles.CardTitle).Weight, f.Resolve(FontRoles.PageTitle).Weight);
        Assert.Equal(f.Resolve(FontRoles.CardTitle).Weight, f.Resolve(FontRoles.Figure).Weight);
        Assert.Equal(f.Resolve(FontRoles.Body).Family, f.Resolve(FontRoles.PageTitle).Family);
        Assert.Equal(400, f.Resolve(FontRoles.Description).Weight);
        Assert.Equal(400, f.Resolve(FontRoles.ChartLabel).Weight);
    }

    [Fact]
    public void A_bigger_or_smaller_Body_moves_the_roles_with_it_inside_their_own_limits()
    {
        var s = SettingsStore.Defaults();
        s.Fonts[FontRoles.Body].Size.Value = 18;
        var f = new FontRuleSet(s.Fonts);
        Assert.Equal([20.0, 28.0, 28.0, 16.0, 14.0], new[] { FontRoles.CardTitle, FontRoles.PageTitle, FontRoles.Figure, FontRoles.Description, FontRoles.ChartLabel }.Select(k => f.Resolve(k).Size));
        s.Fonts[FontRoles.Body].Size.Value = 12;
        f = new FontRuleSet(s.Fonts);
        Assert.Equal([14.0, 22.0, 22.0, 10.0, 8.0], new[] { FontRoles.CardTitle, FontRoles.PageTitle, FontRoles.Figure, FontRoles.Description, FontRoles.ChartLabel }.Select(k => f.Resolve(k).Size));
    }

    [Fact]
    public void Every_role_has_its_definition()
    {
        Assert.All(FontRoles.All, r => Assert.False(string.IsNullOrWhiteSpace(r.Note.English)));
    }

    [Fact]
    public void The_old_text_sizes_key_in_a_settings_file_is_dropped_on_load()
    {
        var dir = Directory.CreateTempSubdirectory().FullName;
        try
        {
            var path = Path.Combine(dir, "settings.json");
            File.WriteAllText(path, "{ \"textSizes\": { \"small\": { \"mode\": \"set\", \"value\": 13 } }, \"fadeSeconds\": 7 }");
            var s = SettingsStore.Load(path);
            Assert.Equal(7, s.FadeSeconds);
            SettingsStore.Save(s, path);
            Assert.DoesNotContain("textSizes", File.ReadAllText(path));   // never read back, never written again
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }
}
