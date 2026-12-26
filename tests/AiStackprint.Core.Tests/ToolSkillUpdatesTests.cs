// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Net;

using AiStackprint.Models;
using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

/// <summary>Skills installed by the skills tool: its lock file, your own changes, and the folder's id asked of GitHub (a fake here).</summary>
public sealed class ToolSkillUpdatesTests : IDisposable
{
    private const string Newer = "e4f5a6b7c8d9e0f1a2b3c4d5e6f7a8b9c0d1e2f3";

    /// <summary>What <c>git write-tree</c> says for the files of <see cref="Install"/>.</summary>
    private const string Installed = "8575349c5728aeda012d89ff99992dc73da93980";
    private readonly string _home = Directory.CreateTempSubdirectory("tool-skills-").FullName;
    private readonly List<string> _entries = [];

    public void Dispose() => Directory.Delete(_home, true);

    private sealed class GitHub(Func<Uri, (HttpStatusCode, string)> answer) : HttpMessageHandler
    {
        public List<Uri> Asked { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Asked.Add(request.RequestUri!);
            var (code, body) = answer(request.RequestUri!);
            return Task.FromResult(new HttpResponseMessage(code) { Content = new StringContent(body) });
        }
    }

    private string Folder(string name) => Path.Combine(_home, ".agents", "skills", name);

    private Item Install(string name, string source = "acme/agent-skills", string type = "github", string hash = Installed, string updated = "2099-01-01T00:00:00Z")
    {
        foreach (var (rel, text) in new[] { ("SKILL.md", "# one\n"), ("a/one.txt", "x\r\n"), ("a.b/two.txt", "y"), ("a-c", "z") })
        {
            var path = Path.Combine(Folder(name), rel);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, text);
        }

        _entries.Add($$"""
            "{{name}}": { "source": "{{source}}", "sourceType": "{{type}}", "skillPath": "skills/{{name}}/SKILL.md", "skillFolderHash": "{{hash}}", "installedAt": "2026-09-22T00:00:00Z", "updatedAt": "{{updated}}" }
            """);
        File.WriteAllText(Path.Combine(_home, ".agents", ".skill-lock.json"), $$"""{ "version": 3, "skills": { {{string.Join(",", _entries)}} } }""");
        return new Item("Skill", name, "", "Shared agents", "User", Path.Combine(Folder(name), "SKILL.md")) { App = "agents" };
    }

    private SkillsLock Lock() => SkillsLock.Read(_home, null);

    private async Task<IReadOnlyList<UpdateItem>> Check(GitHub github, params Item[] items)
    {
        using var http = new HttpClient(github);
        return await new ToolSkillUpdates().CheckAsync(new([], items, http, _home) { SkillsLock = Lock() }, TestContext.Current.CancellationToken);
    }

    [Fact]
    public void The_lock_file_gives_each_skills_source_and_one_that_cannot_be_read_gives_none()
    {
        Install("pdf");

        var s = Lock().Find(Folder("pdf"))!;

        Assert.Equal(("skills tool · acme/agent-skills", "skills/pdf", Installed), (s.Shown.English, s.FolderThere, s.Hash));
        Assert.Null(Lock().Find(Folder("other")));
        Assert.Null(Lock().Find(Path.Combine(_home, ".claude", "skills", "pdf")));   // a copy elsewhere is not known to be the tool's
        File.WriteAllText(Path.Combine(_home, ".agents", ".skill-lock.json"), "{ not json");
        Assert.Empty(Lock().Skills);
    }

    [Fact]
    public void The_folder_id_is_gits_own()
    {
        Install("pdf");

        Assert.Equal(Installed, GitTree.Hash(Folder("pdf")));
    }

    [Fact]
    public void Your_changes_are_files_written_after_the_install_when_the_id_differs()
    {
        Install("same", updated: "2020-01-01T00:00:00Z");
        Install("mode", hash: Newer);   // differs, but nothing was written since: a script's executable mark, which Windows does not keep
        Install("mine", hash: Newer, updated: "2020-01-01T00:00:00Z");

        Assert.Equal(0, GitTree.Changes(Lock().Find(Folder("same"))!));
        Assert.Equal(0, GitTree.Changes(Lock().Find(Folder("mode"))!));
        Assert.Equal(4, GitTree.Changes(Lock().Find(Folder("mine"))!));
        Assert.StartsWith("4 files were changed", UpdateManager.CannotUpdate(Lock().Find(Folder("mine"))!)!.English);
    }

    [Fact]
    public void A_deleted_file_counts_and_an_empty_folder_does_not()
    {
        Install("pdf", updated: "2020-01-01T00:00:00Z");
        Directory.CreateDirectory(Path.Combine(Folder("pdf"), "empty"));
        Assert.Equal(0, GitTree.Changes(Lock().Find(Folder("pdf"))!));   // git does not record it

        File.Delete(Path.Combine(Folder("pdf"), "a-c"));
        foreach (var f in Directory.EnumerateFiles(Folder("pdf"), "*", SearchOption.AllDirectories))
        {
            File.SetLastWriteTimeUtc(f, new(2019, 12, 31, 0, 0, 0, DateTimeKind.Utc));
        }

        Assert.Equal(1, GitTree.Changes(Lock().Find(Folder("pdf"))!));
    }

    [Fact]
    public void A_link_is_never_followed()
    {
        Install("pdf");
        var big = Directory.CreateDirectory(Path.Combine(_home, "elsewhere")).FullName;
        File.WriteAllText(Path.Combine(big, "x.txt"), "x");
        try
        {
            Directory.CreateSymbolicLink(Path.Combine(Folder("pdf"), "link"), big);
        }
        catch (IOException)
        {
            Assert.Skip("This computer does not allow links.");
        }

        Assert.Null(GitTree.Hash(Folder("pdf")));
    }

    [Fact]
    public void A_skill_kept_as_copies_in_each_app_is_not_updated_from_here()
    {
        Install("pdf");
        var file = Path.Combine(_home, ".agents", ".skill-lock.json");
        File.WriteAllText(file, File.ReadAllText(file).Replace("\"installedAt\"", "\"installMode\": \"copy\", \"installedAt\"", StringComparison.Ordinal));

        var s = Lock().Find(Folder("pdf"))!;

        Assert.Null(GitTree.Changes(s));
        Assert.Contains("copy of it in each app's folder", UpdateManager.CannotUpdate(s)!.English);
    }

    [Fact]
    public async Task One_request_per_repository_compares_each_folder()
    {
        var items = new[] { Install("pdf"), Install("new"), Install("gone"), Install("house", "https://user:secret@git.example.org/team", "git") };
        var github = new GitHub(_ => (HttpStatusCode.OK, $$"""
            { "sha": "{{Newer}}", "truncated": false, "tree": [
              { "path": "skills/pdf", "type": "tree", "sha": "{{Installed}}" }, { "path": "skills/new", "type": "tree", "sha": "{{Newer}}" }, { "path": "skills/gone", "type": "blob", "sha": "{{Newer}}" } ] }
            """));

        var r = await Check(github, items);

        Assert.Equal("https://api.github.com/repos/acme/agent-skills/git/trees/HEAD?recursive=1", Assert.Single(github.Asked).AbsoluteUri);
        Assert.Equal([UpdateStatus.UpToDate, UpdateStatus.Available, UpdateStatus.Unknown, UpdateStatus.Unknown], r.Select(i => i.Status));
        Assert.Equal((Installed, Newer, ToolSkillUpdates.Tool), (r[1].Installed, r[1].Latest, r[1].Via));
        Assert.Contains("no folder skills/gone", r[2].Why!.English);
        Assert.Equal(("only GitHub is asked", "skills tool · git.example.org/team"), (r[3].Why?.English, r[3].Source?.English));   // no user name or password
    }

    [Fact]
    public async Task A_private_or_too_large_repository_cannot_be_checked_and_a_refusal_fails_the_source()
    {
        var item = Install("pdf");

        Assert.Contains("no public acme/agent-skills", Assert.Single(await Check(new GitHub(_ => (HttpStatusCode.NotFound, "")), item)).Why!.English);
        Assert.Contains("too large", Assert.Single(await Check(new GitHub(_ => (HttpStatusCode.OK, """{ "sha": "x", "truncated": true, "tree": [] }""")), item)).Why!.English);
        await Assert.ThrowsAsync<SaidException>(() => Check(new GitHub(_ => (HttpStatusCode.Forbidden, "")), item));
    }

    [Theory]
    [InlineData("pdf", true)]
    [InlineData("--all", false)]
    [InlineData("*", false)]
    [InlineData("a b", false)]
    [InlineData("a&calc", false)]
    public void Only_a_plain_name_is_passed_to_the_tool(string name, bool ok) =>
        Assert.Equal(ok ? ["npx", "-y", "skills", "update", name, "-g", "-y"] : null, UpdateManager.ToolCommand(new(name, "", "a/b", true, null, "", null, null, null)));

    [Fact]
    public void A_host_allowed_before_it_was_asked_more_asks_again()
    {
        var s = SettingsStore.Defaults();
        s.UpdateHosts = [GitSkillUpdates.ApiHost, NpmUpdates.RegistryHost];

        Assert.False(UpdateSources.Allowed(s, GitSkillUpdates.ApiHost));
        Assert.True(UpdateSources.AsksAgain(s, GitSkillUpdates.ApiHost));
        Assert.True(UpdateSources.Allowed(s, NpmUpdates.RegistryHost));

        UpdateSources.Allow(s, GitSkillUpdates.ApiHost, true);
        Assert.True(UpdateSources.Allowed(s, GitSkillUpdates.ApiHost));
        Assert.False(UpdateSources.AsksAgain(s, GitSkillUpdates.ApiHost));
        UpdateSources.Allow(s, GitSkillUpdates.ApiHost, false);
        Assert.Equal([NpmUpdates.RegistryHost], s.UpdateHosts);
    }
}
