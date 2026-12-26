// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Buffers.Binary;
using System.Net;
using System.Text;

using AiStackprint.Models;
using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

/// <summary>Skills cloned with git: the clone is read from its .git files, your own changes from its index, and the branch head is asked of GitHub (a fake here).</summary>
public sealed class GitSkillUpdatesTests : IDisposable
{
    private const string Installed = "a1b2c3d4e5f60718293a4b5c6d7e8f9012345678", Newer = "e4f5a6b7c8d9e0f1a2b3c4d5e6f7a8b9c0d1e2f3";
    private readonly string _dir = Directory.CreateTempSubdirectory("git-skills-").FullName;

    public void Dispose() => Directory.Delete(_dir, true);

    private sealed class GitHub(Func<Uri, (HttpStatusCode, string)> answer) : HttpMessageHandler
    {
        public List<HttpRequestMessage> Asked { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Asked.Add(request);
            var (code, body) = answer(request.RequestUri!);
            return Task.FromResult(new HttpResponseMessage(code) { Content = new StringContent(body) });
        }
    }

    /// <summary>A skill folder that is a clone on <paramref name="branch"/> at <see cref="Installed"/>, with its files in the index as committed.</summary>
    private Item Clone(string name, string remote, string branch = "main", bool packed = false)
    {
        var folder = Directory.CreateDirectory(Path.Combine(_dir, "skills", name)).FullName;
        File.WriteAllText(Path.Combine(folder, "SKILL.md"), "# " + name + "\n");
        var git = Directory.CreateDirectory(Path.Combine(folder, ".git")).FullName;
        File.WriteAllText(Path.Combine(git, "HEAD"), $"ref: refs/heads/{branch}\n");
        if (packed)
        {
            File.WriteAllText(Path.Combine(git, "packed-refs"), $"# pack-refs with: peeled\n{Installed} refs/heads/{branch}\n");
        }
        else
        {
            var head = Path.Combine(git, "refs", "heads", branch.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(head)!);
            File.WriteAllText(head, Installed + "\n");
        }

        File.WriteAllText(Path.Combine(git, "config"), $"[core]\n\tbare = false\n[remote \"origin\"]\n\turl = {remote}\n[branch \"{branch}\"]\n\tremote = origin\n\tmerge = refs/heads/{branch}\n");
        WriteIndex(folder, ("SKILL.md", File.ReadAllBytes(Path.Combine(folder, "SKILL.md"))));
        return new Item("Skill", name, "", "claude", "User", Path.Combine(folder, "SKILL.md")) { App = "claude" };
    }

    /// <summary>A version 2 index holding <paramref name="files"/> with their committed content; the stored time is 0, so each file is hashed.</summary>
    private static void WriteIndex(string folder, params (string Path, byte[] Committed)[] files)
    {
        using var ms = new MemoryStream();
        void U32(uint v)
        {
            Span<byte> b = stackalloc byte[4];
            BinaryPrimitives.WriteUInt32BigEndian(b, v);
            ms.Write(b);
        }

        ms.Write("DIRC"u8);
        U32(2);
        U32((uint)files.Length);
        foreach (var (path, committed) in files.OrderBy(f => f.Path, StringComparer.Ordinal))
        {
            var start = ms.Position;
            for (var i = 0; i < 6; i++)
            {
                U32(0);   // ctime, mtime, dev, ino
            }

            U32(0x81A4);   // a regular file, 644
            U32(0);
            U32(0);
            U32((uint)committed.Length);
            ms.Write(GitIndex.BlobSha(committed));
            var name = Encoding.UTF8.GetBytes(path);
            ms.Write([(byte)(name.Length >> 8), (byte)name.Length]);
            ms.Write(name);
            var len = (int)(ms.Position - start);
            ms.Write(new byte[(len + 8) / 8 * 8 - len]);
        }

        File.WriteAllBytes(Path.Combine(folder, ".git", "index"), ms.ToArray());
    }

    private UpdateContext Context(GitHub gh, params Item[] items) => new([], items, new HttpClient(gh), Path.Combine(_dir, "home"));

    [Fact]
    public void A_clone_is_read_from_its_git_files_without_the_password_in_its_remote()
    {
        var skill = Clone("deploy", "https://me:ghp_secret@github.com/acme/skills.git", packed: true);
        var repo = GitRepo.Read(Path.GetDirectoryName(skill.Path)!)!;

        Assert.Equal(("main", Installed, "main"), (repo.Branch, repo.Commit, repo.Upstream));
        Assert.Equal("https://github.com/acme/skills.git", repo.Remote);
        Assert.Equal("github.com/acme/skills", repo.Shown);
        Assert.Equal(("acme", "skills"), repo.GitHub);
        Assert.Equal("git clone · github.com/acme/skills · main", GitSkillUpdates.SourceOf(repo).English);
        Assert.Equal("a1b2c3d", GitRepo.Short(repo.Commit));
        Assert.Null(GitRepo.Read(_dir));   // no .git of its own

        Assert.Equal(("acme", "skills"), (repo with { Remote = "git@github.com:acme/skills.git" }).GitHub);
        Assert.Null((repo with { Remote = "https://git.example.org/team/skills" }).GitHub);
        Assert.Null((repo with { Remote = "https://github.com/acme/../x" }).GitHub);
    }

    [Fact]
    public void Your_own_changes_are_counted_from_the_index_and_line_endings_do_not_count()
    {
        var folder = Path.GetDirectoryName(Clone("deploy", "https://github.com/acme/skills").Path)!;
        var repo = GitRepo.Read(folder)!;
        File.WriteAllText(Path.Combine(folder, "notes.md"), "a\r\nb\r\n");   // checked out with CRLF, committed with LF
        File.WriteAllText(Path.Combine(folder, "run.py"), "print(1)\n");
        WriteIndex(folder, ("SKILL.md", File.ReadAllBytes(Path.Combine(folder, "SKILL.md"))), ("notes.md", "a\nb\n"u8.ToArray()), ("run.py", "print(1)\n"u8.ToArray()));

        Assert.Equal(0, GitIndex.Changes(repo));
        Assert.Null(UpdateManager.CannotUpdate(folder));

        File.WriteAllText(Path.Combine(folder, "run.py"), "print(2)\n");
        File.Delete(Path.Combine(folder, "notes.md"));
        File.WriteAllText(Path.Combine(folder, "untracked.txt"), "not counted");
        Assert.Equal(2, GitIndex.Changes(repo));
        Assert.Equal("2 files have your own changes.", UpdateManager.CannotUpdate(folder)!.English);

        File.WriteAllText(Path.Combine(repo.GitDir, "index"), "not an index");
        Assert.Null(GitIndex.Changes(repo));
        Assert.StartsWith("Its git index cannot be read", UpdateManager.CannotUpdate(folder)!.English);
    }

    [Fact]
    public async Task The_branch_head_is_asked_once_per_repository_and_compared_with_the_commit()
    {
        var gh = new GitHub(u => u.AbsolutePath.EndsWith("/missing/commits/main", StringComparison.Ordinal) ? (HttpStatusCode.NotFound, "{}") : (HttpStatusCode.OK, Newer + "\n"));
        var items = new[]
        {
            Clone("deploy", "https://github.com/acme/skills"), Clone("review", "git@github.com:acme/skills.git"), Clone("gone", "https://github.com/acme/missing"),
            Clone("triage", "https://git.example.org/team/skills"), Clone("feature", "https://github.com/acme/skills", "feat/new")
        };

        var found = await new GitSkillUpdates().CheckAsync(Context(gh, items), TestContext.Current.CancellationToken);

        Assert.Equal(3, gh.Asked.Count);   // acme/skills main, acme/missing main, acme/skills feat/new
        Assert.Contains(gh.Asked, r => r.RequestUri!.AbsoluteUri == "https://api.github.com/repos/acme/skills/commits/feat%2Fnew");
        Assert.All(gh.Asked, r => Assert.Equal("application/vnd.github.sha", r.Headers.Accept.Single().MediaType));
        var deploy = found.Single(i => i.Name == "deploy");
        Assert.Equal((UpdateStatus.Available, Installed, Newer, 0), (deploy.Status, deploy.Installed, deploy.Latest, deploy.Changes));
        Assert.Equal(Path.GetDirectoryName(items[0].Path), deploy.Id);
        Assert.Equal("GitHub has no public branch main in acme/missing", found.Single(i => i.Name == "gone").Why!.English);
        Assert.Equal("only GitHub remotes are asked", found.Single(i => i.Name == "triage").Why!.English);
        Assert.Equal(["acme/missing (main)", "acme/skills (feat/new)", "acme/skills (main)"], GitSkillUpdates.Asked(items));
    }

    [Fact]
    public async Task A_rate_limit_fails_the_source_so_the_last_result_is_kept()
    {
        var gh = new GitHub(_ => (HttpStatusCode.Forbidden, "{\"message\":\"API rate limit exceeded\"}"));

        var e = await Assert.ThrowsAsync<SaidException>(() => new GitSkillUpdates().CheckAsync(Context(gh, Clone("deploy", "https://github.com/acme/skills")), TestContext.Current.CancellationToken));
        Assert.Contains("try again in an hour", e.Message);
    }

    [Fact]
    public async Task An_up_to_date_clone_and_the_update_command_and_backup()
    {
        var skill = Clone("deploy", "https://github.com/acme/skills");
        var gh = new GitHub(_ => (HttpStatusCode.OK, Installed.ToUpperInvariant()));
        var folder = Path.GetDirectoryName(skill.Path)!;

        Assert.Equal(UpdateStatus.UpToDate, Assert.Single(await new GitSkillUpdates().CheckAsync(Context(gh, skill), TestContext.Current.CancellationToken)).Status);
        Assert.Equal(["git", "-C", folder, "pull", "--ff-only"], UpdateManager.GitCommand(folder));
        var change = UpdateManager.Backup(folder, Path.Combine(_dir, "backups"), new DateTime(2026, 12, 19, 9, 12, 0, DateTimeKind.Local));
        Assert.True(File.Exists(Path.Combine(change, "1", "deploy", ".git", "HEAD")));
        Assert.EndsWith("skill-update-20261219-091200", change);
    }
}
