// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>Settings › Tags: every tag with what it is used on; Rename changes it everywhere, Delete (asks first) takes it off every item.</summary>
internal static class TagsSection
{
    public const string Page = "Settings:Tags";

    public static Control Build(Ctx x)
    {
        var all = Tags.All(x.S.Tags);
        var rows = all.Select(t => new TableRow(
        [
            TagUi.Labels([t.Tag])!,
            Txt(Tags.UsedOn(x.S.Tags, t.Tag), TextSize.TableCell),
            W.Row(IconBtn("edit", "Rename tag", () => Fire.Forget(RenameAsync(x, t.Tag))), IconBtn("delete", "Delete tag", () => Fire.Forget(DeleteAsync(x, t.Tag))))
        ])).ToList();
        var table = Table.Build([new Col("Tag", "2*", Min: 120), new Col("Used on", "3*"), Cols.Actions()], rows,
            "No tags yet. Right-click a skill, plugin, server or project, or use the Tags box in a skill's or plugin's details.");
        var note = Txt("Your own labels, saved in AI Stackprint only: no app's files change. They travel with Export and import.", TextSize.Description, false, Muted);
        return Section("tag", $"Tags · {all.Count}", new StackPanel { Spacing = Space.L, Children = { note, table } });
    }

    private static async Task RenameAsync(Ctx x, string tag)
    {
        if (await Dialogs.Text(x.Owner, "Rename tag", $"A new name for \"{tag}\", on every item that has it.", tag, "Rename") is { } name)
        {
            TagUi.Change(x, () => Tags.Rename(x.S.Tags, tag, name), () => x.Go(Page));
        }
    }

    private static async Task DeleteAsync(Ctx x, string tag)
    {
        var on = Tags.UsedOn(x.S.Tags, tag);
        if (await Dialogs.Confirm(x.Owner, "Delete tag", $"Take \"{tag}\" off {on}? The items themselves are not changed.", "Delete", danger: true))
        {
            TagUi.Change(x, () => Tags.Delete(x.S.Tags, tag), () => x.Go(Page));
        }
    }
}
