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
            W.Row(IconBtn("edit", T.Get("tags.rename"), () => Fire.Forget(RenameAsync(x, t.Tag))), IconBtn("delete", T.Get("tags.delete.tip"), () => Fire.Forget(DeleteAsync(x, t.Tag))))
        ])).ToList();
        var table = Table.Build([new Col(T.Get("common.tag"), "2*", Min: 120), new Col(T.Get("tags.usedOn"), "3*"), Cols.Actions()], rows,
            T.Get("tags.noneYet"));
        var note = Txt(T.Get("tags.about"), TextSize.Description, false, Muted);
        return Section("tag", T.Get("tags.title", ("number", all.Count)), new StackPanel { Spacing = Space.L, Children = { note, table } });
    }

    private static async Task RenameAsync(Ctx x, string tag)
    {
        if (await Dialogs.Text(x.Owner, T.Get("tags.rename"), T.Get("tags.rename.text", ("tag", tag)), tag, T.Get("accounts.rename")) is { } name)
        {
            TagUi.Change(x, () => Tags.Rename(x.S.Tags, tag, name), () => x.Go(Page));
        }
    }

    private static async Task DeleteAsync(Ctx x, string tag)
    {
        var on = Tags.UsedOn(x.S.Tags, tag);
        if (await Dialogs.Confirm(x.Owner, T.Get("tags.delete.title"), T.Get("tags.delete.text", ("tag", tag), ("items", on)), T.Get("tags.delete"), danger: true))
        {
            TagUi.Change(x, () => Tags.Delete(x.S.Tags, tag), () => x.Go(Page));
        }
    }
}
