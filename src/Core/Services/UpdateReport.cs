// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>The saved result of the update checks: when the last run was, and what each source found.</summary>
public sealed record UpdateReport(DateTime? CheckedUtc, Dictionary<string, SourceResult> Sources)
{
    public static UpdateReport Empty => new(null, []);

    public IEnumerable<UpdateItem> Items => Sources.Values.SelectMany(s => s.Items);

    /// <summary>The result for one row, by kind, app and id; null when no check has seen it.</summary>
    public UpdateItem? Find(string kind, string app, string id) => Items.FirstOrDefault(i => i.Kind == kind && i.App == app && i.Id == id);

    /// <summary>The items with <paramref name="status"/>, each thing once: a skill folder several apps read counts once.</summary>
    public IEnumerable<UpdateItem> Each(string status) => Items.Where(i => i.Status == status).DistinctBy(i => (i.Kind, i.Kind == "Skill" ? "" : i.App, i.Id));

    /// <summary>How many things have a newer version: a skill folder several apps read counts once.</summary>
    public int Available => Each(UpdateStatus.Available).Count();
}
