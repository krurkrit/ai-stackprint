// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json;

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>
/// Skills installed by the skills tool (<see cref="SkillsLock"/>): the id of the installed folder against the id the same folder has in its GitHub repository now,
/// asked of api.github.com, one request per repository and branch that names only those (no sign-in). Other sources say they cannot be checked.
/// </summary>
public sealed class ToolSkillUpdates : IUpdateSource
{
    private const int MaxReply = 16 << 20;

    /// <summary>The <see cref="UpdateItem.Via"/> of these results: updated with the tool, not with git.</summary>
    public const string Tool = "skills";

    public string Id => "skills-tool";
    public string? Host => GitSkillUpdates.ApiHost;
    public Phrase UsedFor => Phrase.Of("update.for.tool");

    /// <summary>The skill rows the tool installed (a folder several apps read gives one row per app).</summary>
    public static IEnumerable<(ToolSkill Tool, Item Skill)> Installed(IEnumerable<Item> items, SkillsLock locked) =>
        items.Where(i => i.Kind == "Skill" && i.Plugin == null && !i.Bundled && Path.GetFileName(i.Path).Equals("SKILL.md", StringComparison.OrdinalIgnoreCase))
            .Select(i => (Tool: locked.Find(Path.GetDirectoryName(i.Path)!), Skill: i)).Where(p => p.Tool != null).Select(p => (p.Tool!, p.Skill));

    /// <summary>"acme/skills (main)" for each GitHub repository a check asks about, as the consent dialog lists them.</summary>
    public static IReadOnlyList<Phrase> Asked(IEnumerable<Item> items, SkillsLock locked) =>
        [.. Installed(items, locked).Select(p => p.Tool).Where(t => t.CanAsk).DistinctBy(t => $"{t.Source} {t.Ref}", StringComparer.OrdinalIgnoreCase)
            .OrderBy(t => t.Source, StringComparer.OrdinalIgnoreCase).ThenBy(t => t.Ref, StringComparer.OrdinalIgnoreCase)
            .Select(t => Phrase.Of("update.host.repo", ("repo", t.Source), ("branch", t.Ref is { } r ? Phrase.Raw(r) : Phrase.Of("update.host.defaultBranch"))))];

    public async Task<IReadOnlyList<UpdateItem>> CheckAsync(UpdateContext context, CancellationToken ct)
    {
        var res = new List<UpdateItem>();
        var trees = new Dictionary<string, Listing>(StringComparer.OrdinalIgnoreCase);   // one request per repository and branch
        var changes = new Dictionary<string, int?>(StringComparer.OrdinalIgnoreCase);
        foreach (var (tool, skill) in Installed(context.Items, context.SkillsLock ?? SkillsLock.Read()))
        {
            if (!changes.TryGetValue(tool.Folder, out var changed))
            {
                changes[tool.Folder] = changed = GitTree.Changes(tool);
            }

            var (latest, why) = (default(string), tool switch
            {
                { OnGitHub: false } => Phrase.Of("update.why.onlyGitHub"),
                { CanAsk: false } => Phrase.Of("update.why.lockEntry"),
                _ => null
            });
            if (why == null)
            {
                var key = tool.Source + "#" + tool.Ref;
                if (!trees.TryGetValue(key, out var listing))
                {
                    trees[key] = listing = await Ask(context.Http, tool.Source, tool.Ref ?? "HEAD", ct).ConfigureAwait(false);
                }

                (latest, why) = (listing.Folders.GetValueOrDefault(tool.FolderThere!), listing.Why);
                why = latest == null ? why ?? Phrase.Of("update.why.folderGone", ("repo", tool.Source), ("folder", tool.FolderThere!)) : null;
            }

            var status = why != null ? UpdateStatus.Unknown : latest == tool.Hash ? UpdateStatus.UpToDate : UpdateStatus.Available;
            res.Add(new("Skill", tool.Folder, skill.Name, skill.App, tool.Hash, latest, status, why, tool.Shown) { Changes = changed, Via = Tool });
        }

        return res;
    }

    /// <summary>The id of every folder in a repository ("" its root), or why there is none.</summary>
    private sealed record Listing(Dictionary<string, string> Folders, Phrase? Why);

    private static async Task<Listing> Ask(HttpClient http, string repo, string branch, CancellationToken ct)
    {
        const string Host = GitSkillUpdates.ApiHost;
        using var req = new HttpRequestMessage(HttpMethod.Get, $"https://{Host}/repos/{repo}/git/trees/{Uri.EscapeDataString(branch)}?recursive=1");
        req.Headers.UserAgent.ParseAdd("AiStackprint/" + UpdateCheck.Current);
        req.Headers.Accept.ParseAdd("application/vnd.github+json");
        using var res = await http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
        if (res.StatusCode is System.Net.HttpStatusCode.NotFound or System.Net.HttpStatusCode.Conflict or System.Net.HttpStatusCode.UnprocessableEntity)
        {
            return new([], branch == "HEAD" ? Phrase.Of("update.why.repoGone", ("repo", repo)) : Phrase.Of("update.why.repoBranchGone", ("repo", repo), ("branch", branch)));   // gone, private or empty
        }

        if (!res.IsSuccessStatusCode)
        {
            throw GitSkillUpdates.Refused(res.StatusCode);
        }

        if (res.Content.Headers.ContentLength > MaxReply)
        {
            return new([], Phrase.Of("update.why.tooLarge", ("repo", repo)));
        }

        await res.Content.LoadIntoBufferAsync(MaxReply, ct).ConfigureAwait(false);   // a longer reply is an HttpRequestException
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct).ConfigureAwait(false));
        var root = doc.RootElement;
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("sha", out var sha) || !root.TryGetProperty("tree", out var tree) || tree.ValueKind != JsonValueKind.Array)
        {
            throw new SaidException(Phrase.Of("update.host.noFiles", ("host", Host)));
        }

        if (root.TryGetProperty("truncated", out var cut) && cut.ValueKind == JsonValueKind.True)
        {
            return new([], Phrase.Of("update.why.tooLarge", ("repo", repo)));
        }

        var folders = new Dictionary<string, string>(StringComparer.Ordinal) { [""] = sha.GetString() ?? "" };
        foreach (var e in tree.EnumerateArray().Where(e => e.TryGetProperty("type", out var t) && t.ValueEquals("tree")))
        {
            folders[e.GetProperty("path").GetString()!] = e.GetProperty("sha").GetString()!;
        }

        return new(folders, null);
    }
}
