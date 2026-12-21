// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json.Nodes;

using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

/// <summary>Font settings saved under the old names (emphasis, heading, notes...) are kept under the roles named for where they are used.</summary>
public sealed class FontRoleMigrationTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("font-roles-").FullName;

    public void Dispose() => Directory.Delete(_dir, true);

    private string Write(string fonts)
    {
        var file = Path.Combine(_dir, "settings.json");
        File.WriteAllText(file, $$"""{ "version": 1, "fonts": {{fonts}} }""");
        return file;
    }

    [Fact]
    public void A_customised_old_rule_moves_to_its_new_key_and_nothing_resets()
    {
        var s = SettingsStore.Load(Write("""{ "notes": { "parent": "heading", "size": { "mode": "adjust", "value": -5 } }, "heading": { "size": { "mode": "set", "value": 18 }, "weight": { "mode": "set", "value": 600 } }, "log": { "size": { "value": 16 } } }"""));
        var f = new FontRuleSet(s.Fonts);
        Assert.Equal(13, f.Resolve(FontRoles.Description).Size);   // Notes was Headings (18) −5
        Assert.Equal(13, f.Resolve(FontRoles.TableCell).Size);     // the one rule applies to both roles it split into
        Assert.Equal(18, f.Resolve(FontRoles.CardTitle).Size);
        Assert.Equal(16, f.Resolve(FontRoles.Code).Size);
        Assert.Equal(14, f.Resolve(FontRoles.Path).Size);           // Code −2
        Assert.Equal(FontRoles.CardTitle, f.Parent(FontRoles.Description));   // a parent is rewritten, so the block is not reset for naming one that no longer exists
        Assert.DoesNotContain(s.Fonts.Keys, k => k is "emphasis" or "heading" or "notes" or "fine" or "menu" or "page" or "numbers" or "log");
    }

    [Fact]
    public void An_old_export_is_migrated_and_a_file_already_on_the_new_keys_is_left_alone()
    {
        var export = JsonNode.Parse("""{ "fonts": { "emphasis": { "weight": { "mode": "set", "value": 500 } }, "fine": { "size": { "mode": "set", "value": 9 } } } }""")!.AsObject();
        FontRoleMigration.Apply(export);
        var fonts = export["fonts"]!.AsObject();
        Assert.Equal(["name", "chartLabel", "menuSection"], fonts.Select(k => k.Key));

        var already = JsonNode.Parse("""{ "fonts": { "name": { "weight": { "mode": "set", "value": 500 } } } }""")!.AsObject();
        FontRoleMigration.Apply(already);
        Assert.Equal("""{"fonts":{"name":{"weight":{"mode":"set","value":500}}}}""", already.ToJsonString());
    }
}
