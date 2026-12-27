// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>The columns of the Usage tab of the Skills, Plugins, Agents and Commands pages. App and level are on the List tab.</summary>
internal partial class ItemBrowser
{
    private (Col[] Cols, Func<Item, Control>[] Cells) UseColumns()
    {
        var from = From;
        var read = _x.Uses.ByApp != null;
        var shared = UseCells.Shared(_items.Select(i => i.Name));
        (Col Col, Func<Item, Control> Cell)[] own = _kind switch
        {
            "Skill" => [(Cols.Count(T.Get("uses.tokens")), i => Txt("~" + SkillCheck.ListTokens(i).ToString("N0"), TextSize.TableCell))],
            _ => []
        };
        return (
        [
            Cols.Name(NameHead), .. own.Select(o => o.Col), UseCells.LastCol(T.Get("uses.lastUsed")), UseCells.TrendCol(), Cols.Count(T.Get(CountWord))
        ],
        [
            i =>
            {
                var name = Table.NameDesc(i.Name, shared.Contains(i.Name) ? UseCells.Place(_x, [i.App], i.Project, i.Level) : "", marks: _query);
                return Tagged ? TagUi.WithTags(name, Tags.Of(_x.S.Tags, Tags.Key(i))) : name;
            },
            .. own.Select(o => o.Cell),
            i => UseCells.Last(read, UseOf(i), Installed(i)),
            i => UseCells.Trend(UseOf(i), from),
            i => UseCells.Count(read, UseOf(i), from)
        ]);
    }
}
