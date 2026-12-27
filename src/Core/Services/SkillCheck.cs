// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.RegularExpressions;

namespace AiStackprint.Services;

/// <summary>
/// Checks a skill against the Agent Skills format (agentskills.io/specification): name and description rules, size guideline,
/// links that are broken or leave the skill folder, and references nested more than one level. Read-only.
/// </summary>
public static partial class SkillCheck
{
    internal const int NameMax = 64, DescriptionMax = 1024, CompatibilityMax = 500, BodyLines = 500;
    /// <summary>Claude Code: each description is cut at this many characters in the skill list it keeps in context.</summary>
    internal const int ClaudeDescriptionCap = 1536;
    /// <summary>Claude Code: the skill list's budget is 1% of the context window; this is the documented fallback.</summary>
    internal const int ClaudeListingFallback = 8000;

    /// <summary>
    /// The skill list's budget in characters: 1% of the context window at about 4 characters per token (the fallback is the same 1% of a
    /// 200K window), or the fallback when the window is unknown.
    /// </summary>
    public static long ClaudeListingBudget(long? window) => window is > 0 ? window.Value / 100 * 4 : ClaudeListingFallback;

    [GeneratedRegex("^[a-z0-9]+(-[a-z0-9]+)*$")] private static partial Regex NameRule();

    public static List<Finding> Check(string path, SkillDoc doc)
    {
        var f = new List<Finding>();
        var skillMd = Path.GetFileName(path).Equals("SKILL.md", StringComparison.OrdinalIgnoreCase);
        var root = Path.GetDirectoryName(path) ?? "";
        if (skillMd)
        {
            if (!doc.HasFront)
            {
                f.Add(new(Phrase.Of("finding.skill.noFront")));
            }
            else if (!doc.FrontClosed)
            {
                f.Add(new(Phrase.Of("finding.skill.frontOpen")));
            }
            else
            {
                var name = doc.Get("name");
                var folder = Path.GetFileName(root);
                if (name == "")
                {
                    f.Add(new(Phrase.Of("finding.skill.noName")));
                }
                else
                {
                    if (name.Length > NameMax)
                    {
                        f.Add(new(Phrase.Of("finding.skill.longName", ("length", name.Length), ("limit", NameMax))));
                    }

                    if (!NameRule().IsMatch(name))
                    {
                        f.Add(new(Phrase.Of("finding.skill.nameForm")));
                    }

                    if (!name.Equals(folder, StringComparison.Ordinal))
                    {
                        f.Add(new(Phrase.Of("finding.skill.nameFolder", ("name", name), ("folder", folder)), false));
                    }
                }
                var desc = doc.Get("description");
                if (desc == "")
                {
                    f.Add(new(Phrase.Of("finding.skill.noDescription")));
                }
                else if (desc.Length > DescriptionMax)
                {
                    f.Add(new(Phrase.Of("finding.skill.longDescription", ("length", desc.Length), ("limit", DescriptionMax))));
                }

                if (doc.Get("compatibility").Length > CompatibilityMax)
                {
                    f.Add(new(Phrase.Of("finding.skill.compatibility", ("limit", CompatibilityMax))));
                }
            }
            if (doc.Lines > BodyLines)
            {
                f.Add(new(Phrase.Of("finding.skill.longBody", ("lines", doc.Lines), ("limit", BodyLines)), false));
            }
        }
        f.AddRange(LinkFindings(root, path, doc.Body, nested: skillMd));
        return f;
    }

    /// <summary>Broken links, links that leave the folder and (from SKILL.md) references that link on to further files.</summary>
    private static IEnumerable<Finding> LinkFindings(string root, string file, string md, bool nested)
    {
        foreach (var link in SkillDoc.Links(md))
        {
            if (SkillDoc.IsExternal(link) || link.StartsWith('#'))
            {
                continue;
            }

            var full = SkillDoc.Resolve(root, file, link);
            if (full == null)
            {
                yield return new(Phrase.Of("finding.skill.linkOutside", ("link", link)));
                continue;
            }
            if (!File.Exists(full) && !Directory.Exists(full))
            {
                yield return new(Phrase.Of("finding.skill.brokenLink", ("link", link)));
                continue;
            }
            if (!nested || !full.EndsWith(".md", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            List<string> further;
            try { further = [.. SkillDoc.Links(SkillDoc.Read(full).Body).Where(l => SkillDoc.Resolve(root, full, l) is { } p && p.EndsWith(".md", StringComparison.OrdinalIgnoreCase))]; }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { continue; }
            if (further.Count > 0)
            {
                yield return new(Phrase.Of("finding.skill.nested", ("link", link), ("files", Phrase.List(further, 3))), false);
            }
        }
    }

    /// <summary>Characters Claude Code keeps in context to list these skills (name + description, each capped).</summary>
    public static int ClaudeListing(IEnumerable<(string Name, string Description)> skills) =>
        skills.Sum(s => Math.Min(ClaudeDescriptionCap, s.Description.Length) + s.Name.Length + 4);

    /// <summary>About how many tokens a skill's name and description take in every session: none for one only the user can start.</summary>
    public static int ListTokens(Models.Item skill) => skill.Invokers.Contains("Agent") ? ClaudeListing([(skill.Name, skill.Description)]) / 4 : 0;
}
