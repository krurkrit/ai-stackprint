// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

namespace AiStackprint.Ui;

/// <summary>What the update check found, in words: how many are left, what cannot be checked and why (<see cref="UpdateSummary"/> counts them).</summary>
internal static class UpdateNames
{
    /// <summary>"… and 2 more plugins" or "… and 3 more: 2 plugins, 1 skill" for the items past the first <paramref name="shown"/>; null when none are left.</summary>
    public static string? More(IReadOnlyList<UpdateItem> items, int shown)
    {
        var rest = UpdateSummary.ByKind(items.Skip(shown));
        return rest.Count switch
        {
            0 => null,
            1 => MoreOf(rest[0].Kind, rest[0].Count),
            _ => T.Get("update.moreOf", ("number", rest.Sum(r => r.Count)), ("items", string.Join(", ", rest.Select(r => Count(r.Kind, r.Count)))))
        };
    }

    /// <summary>"2 plugins cannot be checked." or "3 cannot be checked: 2 plugins, 1 skill."; null when everything can be.</summary>
    public static string? CannotCheck(IReadOnlyList<UpdateItem> unknown)
    {
        var kinds = UpdateSummary.ByKind(unknown);
        return kinds.Count switch
        {
            0 => null,
            1 => T.Get("update.unknown", ("items", Count(kinds[0].Kind, kinds[0].Count))),
            _ => T.Get("update.unknownOf", ("number", kinds.Sum(k => k.Count)), ("items", string.Join(", ", kinds.Select(k => Count(k.Kind, k.Count)))))
        };
    }

    /// <summary>Why each one cannot be checked, a line each ("pdf-tools@mk (Plugin): …"); past <paramref name="max"/> lines, how many more.</summary>
    public static string Why(IReadOnlyList<UpdateItem> unknown, int max = 10)
    {
        var lines = unknown.Take(max).Select(i => T.Get("update.unknown.why", ("name", i.Name), ("kind", ItemNames.Kind(i.Kind)), ("why", i.Why ?? Phrase.Of("update.unknown.noReason")))).ToList();
        if (unknown.Count > max)
        {
            lines.Add(T.Get("dashboard.changes.more", ("number", unknown.Count - max)));
        }

        return string.Join("\n", lines);
    }

    private static string MoreOf(string kind, int n) => kind switch
    {
        "App" => T.Get("update.more.app", ("count", n)),
        "Plugin" => T.Get("update.more.plugin", ("count", n)),
        _ => T.Get("update.more.skill", ("count", n))
    };

    /// <summary>"1 plugin", "2 plugins".</summary>
    public static string Count(string kind, int n) => kind switch
    {
        "App" => T.Get("common.apps", ("count", n)),
        "Plugin" => T.Get("update.count.plugin", ("count", n)),
        "Skill" => T.Get("update.count.skill", ("count", n)),
        _ => $"{n} {kind}"
    };
}
