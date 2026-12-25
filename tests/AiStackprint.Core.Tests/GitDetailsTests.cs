// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.IO.Compression;
using System.Text;

using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

/// <summary>A project's Git card, read from made-up .git files: nothing here runs git.</summary>
public sealed class GitDetailsTests : IDisposable
{
    private const string Sha = "a1b2c3d4e5f60718293a4b5c6d7e8f9012345678", Old = "0000000000000000000000000000000000000000";
    private const long At = 1_790_000_000;
    private readonly string _dir = Directory.CreateTempSubdirectory("git-details-").FullName;

    public void Dispose() => Directory.Delete(_dir, true);

    private string Repo(string config = "")
    {
        var folder = Path.Combine(_dir, "shop");
        Write("shop/.git/HEAD", "ref: refs/heads/main\n");
        Write("shop/.git/refs/heads/main", Sha + "\n");
        Write("shop/.git/config", "[remote \"origin\"]\n\turl = https://me:secret@github.com/acme/shop.git\n" + config);
        return folder;
    }

    private void Write(string rel, string text)
    {
        var path = Path.Combine(_dir, rel.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    private void Commit(string message)
    {
        var body = $"tree {Sha}\nauthor A <a@b.c> 1 +0000\ncommitter A <a@b.c> {At} +0700\n\n{message}";
        var path = Path.Combine(_dir, "shop", ".git", "objects", Sha[..2], Sha[2..]);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var zlib = new ZLibStream(File.Create(path), CompressionMode.Compress);
        zlib.Write(Encoding.UTF8.GetBytes($"commit {body.Length}\0{body}"));
    }

    [Fact]
    public void The_last_commit_comes_from_its_object_and_the_followed_branch_from_the_config()
    {
        var folder = Repo("[branch \"main\"]\n\tremote = origin\n\tmerge = refs/heads/trunk\n");
        Commit("feat: cart totals\n\nWith a body.\n");
        var g = GitDetails.Read(folder)!;
        Assert.Equal(("main", "origin/trunk", "feat: cart totals"), (g.Repo.Branch, g.Follows, g.Subject));
        Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(At).LocalDateTime, g.When);
        Assert.Equal("github.com/acme/shop", g.Repo.Shown);
    }

    [Fact]
    public void A_packed_commit_is_read_from_the_log_only_when_it_was_made_here()
    {
        var folder = Repo();
        Write("shop/.git/logs/HEAD", $"{Old} {Sha} A <a@b.c> {At} +0700\tcommit (initial): first: step\n{Sha} {Sha} A <a@b.c> {At + 9} +0700\tcheckout: moving from x to main\n");
        var g = GitDetails.Read(folder)!;
        Assert.Equal("first: step", g.Subject);
        Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(At).LocalDateTime, g.When);
        Assert.Null(g.Follows);   // no branch section: nothing is followed

        Write("shop/.git/logs/HEAD", $"{Old} {Sha} A <a@b.c> {At} +0700\tclone: from https://github.com/acme/shop\n");
        g = GitDetails.Read(folder)!;
        Assert.Equal((null, null), (g.Subject, g.When));
        Assert.Equal(Sha, g.Repo.Commit);
    }

    [Fact]
    public void A_damaged_object_gives_no_subject()
    {
        var folder = Repo();
        Write($"shop/.git/objects/{Sha[..2]}/{Sha[2..]}", "not zlib");
        Assert.Null(GitDetails.Read(folder)!.Subject);
    }

    [Fact]
    public void Worktrees_are_listed_with_their_branch_and_a_removed_one_is_left_out()
    {
        var folder = Repo();
        var tree = Path.Combine(folder, ".claude", "worktrees", "tax");
        Write("shop/.claude/worktrees/tax/.git", "gitdir: " + Path.Combine(folder, ".git", "worktrees", "tax"));
        Write("shop/.git/worktrees/tax/gitdir", Path.Combine(tree, ".git") + "\n");
        Write("shop/.git/worktrees/tax/HEAD", "ref: refs/heads/claude/tax\n");
        Write("shop/.git/worktrees/tax/commondir", "../..\n");
        Write("shop/.git/worktrees/gone/gitdir", Path.Combine(_dir, "gone", ".git") + "\n");
        var only = Assert.Single(GitDetails.Read(folder)!.Worktrees);
        Assert.Equal((tree, "claude/tax"), (only.Folder, only.Branch));
        Assert.Empty(GitDetails.Read(tree)!.Worktrees);   // the worktree itself is not its own other one
    }

    [Fact]
    public void A_folder_inside_a_repository_reads_that_repository_and_one_outside_reads_none()
    {
        var folder = Repo();
        var inside = Directory.CreateDirectory(Path.Combine(folder, "src", "app")).FullName;
        Assert.Equal(folder, GitDetails.Read(inside)!.Repo.Folder);
    }
}
