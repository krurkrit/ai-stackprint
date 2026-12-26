// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.RegularExpressions;

namespace AiStackprint.Services;

/// <summary>One skill in the lock file of the skills tool (<see cref="SkillsLock"/>): where it came from and what was installed.</summary>
/// <param name="Folder">Its folder on this computer.</param>
/// <param name="Source">"acme/agent-skills" for GitHub, else the address the tool recorded, without any user name in it.</param>
/// <param name="Ref">The branch or tag it was installed from; null: the repository's default branch.</param>
/// <param name="FolderThere">The skill's folder in the repository; empty for its root, null when not recorded.</param>
/// <param name="Hash">Git's id of that folder's content as installed; null when not recorded.</param>
public sealed partial record ToolSkill(string Name, string Folder, string Source, bool OnGitHub, string? Ref, string? FolderThere, string? Hash, DateTime? InstalledUtc, DateTime? UpdatedUtc)
{
    /// <summary>The tool keeps a real copy in each app's folder (its copy mode) and an update rewrites them all, so AI Stackprint does not update it.</summary>
    public bool Copies { get; init; }

    /// <summary>"skills tool · acme/agent-skills", as the Source column shows it.</summary>
    public Phrase Shown => Phrase.Dots(Phrase.Of("update.source.tool"), Source == "" ? Phrase.Of("update.source.notRecorded") : Phrase.Raw(Source), Ref is { } r ? Phrase.Raw(r) : null);

    /// <summary>The name can be passed to the tool: one plain word, so it is never read as an option or as a pattern that names other skills.</summary>
    public bool SafeName => PlainName().IsMatch(Name);

    /// <summary>The repository and branch can be asked about, and there is something to compare.</summary>
    public bool CanAsk => OnGitHub && Repository().IsMatch(Source) && (Ref == null || GitRepo.SafeBranch(Ref)) && FolderThere != null && Hash != null;

    [GeneratedRegex("^[A-Za-z0-9][A-Za-z0-9._-]{0,99}$")]
    private static partial Regex PlainName();

    [GeneratedRegex("^[A-Za-z0-9][A-Za-z0-9-]*/[A-Za-z0-9_-][A-Za-z0-9._-]*$")]
    private static partial Regex Repository();
}
