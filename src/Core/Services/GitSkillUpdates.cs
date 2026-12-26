// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>
/// Skills whose folder is a git clone of a GitHub repository: the commit the folder is at (read from its <c>.git</c> files) against the head of the branch it
/// follows, asked of api.github.com, one request per repository and branch that names only those (no sign-in). Clones of other hosts, and folders that are not
/// on a branch, say they cannot be checked. Each result also counts your own changes (<see cref="GitIndex"/>), which an update refuses.
/// </summary>
public sealed class GitSkillUpdates : IUpdateSource
{
    public const string ApiHost = "api.github.com";
    private const int MaxReply = 1000;

    public string Id => "git";
    public string? Host => ApiHost;
    public Phrase UsedFor => Phrase.Of("update.for.git");

    /// <summary>The skill rows whose folder is a clone, with that clone (a folder several apps read gives one row per app).</summary>
    public static IEnumerable<(GitRepo Repo, Item Skill)> Clones(IEnumerable<Item> items) =>
        items.Where(i => i.Kind == "Skill" && i.Plugin == null && !i.Bundled && Path.GetFileName(i.Path).Equals("SKILL.md", StringComparison.OrdinalIgnoreCase))
            .Select(i => (Repo: GitRepo.Read(Path.GetDirectoryName(i.Path)!), Skill: i)).Where(c => c.Repo != null).Select(c => (c.Repo!, c.Skill));

    /// <summary>"acme/skills (main)" for each GitHub repository and branch a check asks about, as the consent dialog lists them.</summary>
    public static IReadOnlyList<string> Asked(IEnumerable<Item> items) =>
        [.. Clones(items).Select(c => c.Repo).Where(r => r.GitHub != null && GitRepo.SafeBranch(r.Upstream)).Select(r => $"{r.GitHub!.Value.Owner}/{r.GitHub.Value.Repo} ({r.Upstream})")
            .Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase)];

    /// <summary>"git clone · github.com/acme/skills · main", as the Source column shows it.</summary>
    public static Phrase SourceOf(GitRepo repo) =>
        Phrase.Dots(Phrase.Of("update.source.git"), repo.Shown is { } s ? Phrase.Raw(s) : null, repo.Upstream is { } b ? Phrase.Raw(b) : null);

    public async Task<IReadOnlyList<UpdateItem>> CheckAsync(UpdateContext context, CancellationToken ct)
    {
        var res = new List<UpdateItem>();
        var heads = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);   // one request per repository and branch
        var changes = new Dictionary<string, int?>(StringComparer.OrdinalIgnoreCase);   // one read of each folder's index
        foreach (var (repo, skill) in Clones(context.Items))
        {
            var source = SourceOf(repo);
            if (!changes.TryGetValue(repo.Folder, out var changed))
            {
                changes[repo.Folder] = changed = GitIndex.Changes(repo);
            }

            UpdateItem Item(string? latest, string status, Phrase? why = null) =>
                new("Skill", repo.Folder, skill.Name, skill.App, repo.Commit, latest, status, why, source) { Changes = changed };

            if (repo.GitHub is not { } gh)
            {
                res.Add(Item(null, UpdateStatus.Unknown, Phrase.Of(repo.Remote == null ? "update.why.noRemote" : "update.why.onlyGitHubRemotes")));
            }
            else if (repo.Branch == null || !GitRepo.SafeBranch(repo.Upstream))
            {
                res.Add(Item(null, UpdateStatus.Unknown, Phrase.Of("update.why.noBranch")));
            }
            else if (repo.Commit == null)
            {
                res.Add(Item(null, UpdateStatus.Unknown, Phrase.Of("update.why.noCommit")));
            }
            else
            {
                var key = $"{gh.Owner}/{gh.Repo}#{repo.Upstream}";
                if (!heads.TryGetValue(key, out var head))
                {
                    heads[key] = head = await Head(context.Http, gh.Owner, gh.Repo, repo.Upstream!, ct).ConfigureAwait(false);
                }

                res.Add(head == null
                    ? Item(null, UpdateStatus.Unknown, Phrase.Of("update.why.branchGone", ("branch", repo.Upstream!), ("repo", $"{gh.Owner}/{gh.Repo}")))
                    : Item(head, string.Equals(head, repo.Commit, StringComparison.OrdinalIgnoreCase) ? UpdateStatus.UpToDate : UpdateStatus.Available));
            }
        }

        return res;
    }

    internal static SaidException Refused(System.Net.HttpStatusCode code) => new(code is System.Net.HttpStatusCode.Forbidden or System.Net.HttpStatusCode.TooManyRequests
        ? Phrase.Of("update.host.limited", ("host", ApiHost), ("code", (int)code)) : Phrase.Of("update.host.answered", ("host", ApiHost), ("code", (int)code)));

    /// <summary>The commit id at the head of a branch (GitHub sends only the id for this media type), or null when there is no such public branch.</summary>
    private static async Task<string?> Head(HttpClient http, string owner, string repo, string branch, CancellationToken ct)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, $"https://{ApiHost}/repos/{owner}/{repo}/commits/{Uri.EscapeDataString(branch)}");
        req.Headers.UserAgent.ParseAdd("AiStackprint/" + UpdateCheck.Current);
        req.Headers.Accept.ParseAdd("application/vnd.github.sha");
        using var res = await http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
        if (res.StatusCode is System.Net.HttpStatusCode.NotFound or System.Net.HttpStatusCode.UnprocessableEntity)
        {
            return null;   // no such repository or branch, or a private one
        }

        if (!res.IsSuccessStatusCode)
        {
            throw Refused(res.StatusCode);
        }

        if (res.Content.Headers.ContentLength > MaxReply)
        {
            throw new SaidException(Phrase.Of("update.host.tooLarge", ("host", ApiHost)));
        }

        var sha = (await res.Content.ReadAsStringAsync(ct).ConfigureAwait(false)).Trim();
        return sha.Length is 40 or 64 && sha.All(Uri.IsHexDigit) ? sha.ToLowerInvariant() : throw new SaidException(Phrase.Of("update.host.noCommit", ("host", ApiHost)));
    }
}
