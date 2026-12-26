// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json.Nodes;

using AiStackprint.Models;
using AiStackprint.Services;
using Xunit;

namespace AiStackprint.Core.Tests;

/// <summary>Your own tags: keys, adding and removing, rename, delete, the filter values, and the file.</summary>
public sealed class TagsTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "sp-tags-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_dir))
        {
            Directory.Delete(_dir, true);
        }
    }

    private static Item Skill(string name) => new("Skill", name, "", "Claude Code", "User", "/u/.claude/skills/" + name + "/SKILL.md") { App = "claude-code" };

    [Fact]
    public void The_same_skill_after_a_rescan_has_the_same_key_and_another_does_not()
    {
        Assert.Equal(Tags.Key(Skill("pdf")), Tags.Key(Skill("pdf")));
        Assert.NotEqual(Tags.Key(Skill("pdf")), Tags.Key(Skill("docx")));
        Assert.Equal("skill", Tags.KindOf(Tags.Key(Skill("pdf"))));
        Assert.Equal("project", Tags.KindOf(Tags.ProjectKey("/code/a")));
    }

    [Fact]
    public void A_plugin_keeps_its_tags_when_an_update_moves_it_to_a_new_version_folder()
    {
        static Item Plugin(string version) => new("Plugin", "pdf-tools@market", "", "Claude Code", "User", "/u/.claude/plugins/cache/market/pdf-tools/" + version) { App = "claude-code" };
        static Item Inside(string version) => new("Skill", "pdf", "", "Claude Code", "User", $"/u/.claude/plugins/cache/market/pdf-tools/{version}/skills/pdf/SKILL.md")
        {
            App = "claude-code",
            Plugin = "pdf-tools@market"
        };
        static McpServer Server(string version) => new("pdf", "node x", $"/u/.claude/plugins/cache/market/pdf-tools/{version}/.mcp.json", null, false) { Plugin = "pdf-tools@market" };

        Assert.Equal(Tags.Key(Plugin("1.0.0")), Tags.Key(Plugin("1.1.0")));
        Assert.Equal(Tags.Key(Inside("1.0.0")), Tags.Key(Inside("1.1.0")));
        Assert.Equal(Tags.Key(Server("1.0.0")), Tags.Key(Server("1.1.0")));
    }

    [Fact]
    public void A_tag_is_cleaned_kept_in_its_first_spelling_and_not_added_twice()
    {
        var set = new TagSet();
        var a = Tags.Key(Skill("a"));
        var b = Tags.Key(Skill("b"));
        Assert.True(Tags.Set(set, a, "  Review   later ", true));
        Assert.False(Tags.Set(set, a, "review later", true));
        Assert.True(Tags.Set(set, b, "REVIEW LATER", true));
        Assert.Equal(["Review later"], Tags.Of(set, b));
        Assert.False(Tags.Set(set, a, "No tag", true));   // reserved for the filter
        Assert.Null(Tags.Clean("   "));
        Assert.Equal(Tags.MaxLength, Tags.Clean(new string('x', 80))!.Length);
    }

    [Fact]
    public void Removing_the_last_tag_forgets_the_item_and_the_filter_says_no_tag()
    {
        var set = new TagSet();
        var a = Tags.Key(Skill("a"));
        Tags.Set(set, a, "work", true);
        Assert.Equal(["work"], Tags.FilterValues(set, a));
        Assert.True(Tags.Set(set, a, "WORK", false));
        Assert.Empty(set.Items);
        Assert.Equal([Tags.NoTag], Tags.FilterValues(set, a));
        Assert.Equal(["a", "B", Tags.NoTag], Tags.FilterOrder([Tags.NoTag, "B", "a"]));
    }

    [Fact]
    public void Rename_merges_into_an_existing_tag_and_delete_takes_it_off_everything()
    {
        var set = new TagSet();
        var a = Tags.Key(Skill("a"));
        var b = Tags.Key(Skill("b"));
        Tags.Set(set, a, "wip", true);
        Tags.Set(set, a, "work", true);
        Tags.Set(set, b, "wip", true);
        Tags.Set(set, Tags.ProjectKey("/code/x"), "work", true);

        Assert.True(Tags.Rename(set, "wip", "Work"));
        Assert.Equal(["Work"], Tags.Of(set, a));   // one tag, not two
        Assert.Equal(["Work"], Tags.Of(set, b));
        Assert.Equal([("Work", 3)], Tags.All(set));
        Assert.Equal("2 skills, 1 project", Tags.UsedOn(set, "work"));

        Assert.True(Tags.Delete(set, "work"));
        Assert.Empty(set.Items);
    }

    [Fact]
    public void Tags_are_saved_and_read_back()
    {
        var file = Path.Combine(_dir, "tags.json");
        var set = new TagSet();
        Tags.Set(set, Tags.Key(Skill("a")), "keep", true);
        TagStore.Save(set, file);
        Assert.Equal(["keep"], Tags.Of(TagStore.Load(file), Tags.Key(Skill("a"))));
        Assert.Empty(TagStore.Load(Path.Combine(_dir, "none.json")).Items);
    }

    private DataFiles Files(string home)
    {
        var d = Directory.CreateDirectory(Path.Combine(_dir, home, ".ai-stackprint")).FullName;
        return new(Path.Combine(d, "settings.json"), Path.Combine(d, "models.json"), Path.Combine(d, "apps.json"), Path.Combine(d, "projects.json"), Path.Combine(d, "backups"),
            Path.Combine(_dir, home), null, Path.Combine(d, "tags.json"));
    }

    [Fact]
    public void Tags_travel_with_the_projects_with_paths_from_the_home_folder_and_merge_into_mine()
    {
        var there = Files("ann");
        var here = Files("bob");
        var set = new TagSet();
        Tags.Set(set, Tags.ProjectKey(Path.Combine(there.Home, "code", "app")), "work", true);
        TagStore.Save(set, there.Tags!);
        var mine = new TagSet();
        Tags.Set(mine, Tags.ProjectKey(Path.Combine(here.Home, "code", "app")), "keep", true);
        TagStore.Save(mine, here.Tags!);

        var export = JsonNode.Parse(DataExport.Build(DataParts.Projects, false, there, new DateOnly(2026, 12, 20)).ToJsonString())!.AsObject();
        Assert.Contains("project|~/code/app", export["tags"]!.AsObject().Select(kv => kv.Key));

        var plan = DataImport.Plan(export.ToJsonString(), here);
        Assert.Contains(plan.Changes, c => c.What == "Tags" && c.After?.English == "1 tag added");
        var backup = DataImport.Apply(plan, here, new Dictionary<string, string>(), DateTime.Now);
        Assert.NotNull(backup);
        Assert.True(File.Exists(Path.Combine(backup, "tags.json")));   // backed up first: History can put it back
        Assert.Equal(["keep", "work"], Tags.Of(TagStore.Load(here.Tags!), Tags.ProjectKey(Path.Combine(here.Home, "code", "app"))));
    }
}
