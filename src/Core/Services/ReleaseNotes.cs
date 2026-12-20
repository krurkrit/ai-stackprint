// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>A GitHub release's notes (git-cliff Markdown: "### New" then "- item" lines) as groups, for the What's new card and dialog.</summary>
public sealed record ReleaseNotes(IReadOnlyList<ReleaseNotes.Group> Groups)
{
    /// <summary>A heading of the notes (New, Fixed, Faster …) and its items.</summary>
    public sealed record Group(string Title, IReadOnlyList<string> Items);

    /// <summary>The groups of <paramref name="markdown"/>; empty groups and lines outside a group are left out. Never throws.</summary>
    public static ReleaseNotes Parse(string? markdown)
    {
        var groups = new List<Group>();
        string? title = null;
        var items = new List<string>();
        foreach (var raw in (markdown ?? "").Split('\n'))
        {
            var line = raw.Trim();
            if (line.StartsWith("### ", StringComparison.Ordinal) || line.StartsWith("## ", StringComparison.Ordinal))
            {
                Flush();
                title = line.StartsWith("### ", StringComparison.Ordinal) ? line[4..].Trim() : null;   // "## 0.8.0 (date)" is the release's own title, not a group
            }
            else if (title != null && (line.StartsWith("- ", StringComparison.Ordinal) || line.StartsWith("* ", StringComparison.Ordinal)) && line.Length > 2)
            {
                items.Add(line[2..].Trim());
            }
        }

        Flush();
        return new ReleaseNotes(groups);

        void Flush()
        {
            if (title != null && items.Count > 0)
            {
                groups.Add(new Group(title, [.. items]));
            }

            items.Clear();
        }
    }

    public bool IsEmpty => Groups.Count == 0;

    /// <summary>How many items the group has; 0 when there is none.</summary>
    public int Count(string title) => Groups.FirstOrDefault(g => string.Equals(g.Title, title, StringComparison.OrdinalIgnoreCase))?.Items.Count ?? 0;

    /// <summary>The first <paramref name="n"/> items of the first group (New): what the card after an update shows.</summary>
    public IReadOnlyList<string> Highlights(int n) => Groups.Count == 0 ? [] : [.. Groups[0].Items.Take(n)];
}
