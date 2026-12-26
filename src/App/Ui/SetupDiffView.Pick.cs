// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Threading;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>The title of a side: a drop-down of the copies of the item (each named by the apps holding it), to show another one on that side.</summary>
internal sealed partial class SetupDiffView
{
    /// <summary>The side's title: a drop-down of the other copies when there is a choice, else just its name.</summary>
    private Control Title(Pane p)
    {
        if (_row is not { } row)
        {
            return Txt(p.Title, TextSize.Badge, true);
        }

        var other = p.Side == 0 ? _right : _left;
        var swap = p.Side == 0 ? T.Get("sync.pick.onRight") : T.Get("sync.pick.onLeft");
        var otherText = other >= 0 ? Current(_panes[1 - p.Side] ?? p) : "";
        var choices = new List<Choice>();
        for (var v = 0; v < row.Versions.Count; v++)
        {
            var version = row.Versions[v];
            var meta = T.Get("sync.pick.edited", ("date", T.Date(version.Edited, "date.day")))
                + (v != 0 ? "" : " · " + (row.Reference == null ? T.Get("sync.pick.isMostCommon") : T.Get("sync.pick.isReference")));
            if (v != other && other >= 0 && Differs(row, version, otherText) is { } lines)
            {
                meta += " · " + (lines == 0 ? T.Get("sync.pick.same") : T.Get("sync.pick.lines", ("count", lines)));
            }

            choices.Add(new(v, string.Join(", ", version.Apps.Select(x.AppName)), meta, v == other ? swap : null));
        }

        if (NewApp() is { } app && NewCopy(row) is { Why: null } && (p.New || other >= 0))
        {
            choices.Add(new(-1, T.Get("sync.newCopy", ("app", x.AppName(app))), T.Get("sync.pick.new"), other < 0 ? swap : null));
        }

        if (choices.Count < 2 || choices.Find(c => c.Version == p.Version) is not { } current)
        {
            return Txt(p.Title, TextSize.Badge, true);
        }

        var picker = new ComboBox
        {
            MinHeight = Sizes.CompactControl,
            HorizontalAlignment = HorizontalAlignment.Left,
            ItemsSource = choices,
            SelectedItem = current,
            ItemTemplate = new FuncDataTemplate<Choice>((c, _) => Row(Txt(c.Apps, TextSize.Badge, true), Txt(c.Meta, TextSize.Description, false, Muted),
                c.Note == null ? new Border() : Txt(c.Note, TextSize.Description, false, WarningKey))),
            SelectionBoxItemTemplate = new FuncDataTemplate<Choice>((c, _) => Txt(c.Apps, TextSize.Badge, true)),
        };
        var side = p.Side;
        picker.SelectionChanged += (_, _) =>
        {
            if (picker.SelectedItem is Choice { } c && c.Version != p.Version)
            {
                if (c.Version == other)
                {
                    Swap();
                }
                else
                {
                    Fire.Forget(ShowAsync(side, c.Version));
                }
            }
        };
        Avalonia.Controls.ToolTip.SetTip(picker, T.Get("sync.pick.tip"));
        return picker;
    }

    /// <summary>A copy to show on a side (-1: a new copy), how it reads in the list, and where it is shown already (null: nowhere).</summary>
    private sealed record Choice(int Version, string Apps, string Meta, string? Note);

    /// <summary>How many lines differ between a copy and the other side's text (null: it cannot be compared, a binary or too big file).</summary>
    private int? Differs(SetupRow row, SetupVersion v, string otherText)
    {
        var (text, placeholder) = Read(row, v, ShownFile(row));
        return placeholder != null ? null : SideDiff.Of(text, otherText).Blocks.Sum(b => Math.Max(b.LeftCount, b.RightCount));
    }

    /// <summary>Shows <paramref name="version"/> on <paramref name="side"/> (-1: a new copy); text typed on that side is dropped, after asking.</summary>
    private async Task ShowAsync(int side, int version)
    {
        if (_panes[side] is { } p && Edited(p) && !await Dialogs.Confirm(x.Owner, T.Get("sync.discard.title"), T.Get("sync.discard.side"), T.Get("sync.discard"), true))
        {
            Relayout();   // the drop-down shows the copy that is still there
            return;
        }

        if (_panes[side] is { App: { } app })
        {
            foreach (var key in _edits.Keys.Where(k => k.App == app).ToList())
            {
                _edits.Remove(key);
            }
        }

        if (side == 0)
        {
            _left = version;
        }
        else
        {
            _right = version;
        }

        _at = -1;
        ResetSides();
        Dispatcher.UIThread.Post(() => _body.Content = Compose());
    }
}
