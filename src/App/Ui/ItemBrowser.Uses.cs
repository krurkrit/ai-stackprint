// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>The Usage tab of the Skills, Plugins, Agents and Commands pages: the chart above the list, the Used filter, Remove unused (skills), and what an item's own Usage tab shows.</summary>
internal partial class ItemBrowser
{
    private readonly bool _showUses;
    private ContentControl _useHost = new();                     // the card's place; a new one once the page is left
    private Button? _removeUnused;
    private Dictionary<Item, UseHistory> _uses = [];             // of the items shown now
    private Action? _show;                                       // what the shared logs draw when read

    /// <summary>The Usage tab shows; List otherwise. The logs are read only for it.</summary>
    private bool OnUsage => _showUses && UseTabs.OnUsage(_x, _kind);

    private DateOnly From => UseCells.From(_x);

    private UseHistory UseOf(Item i) => _uses.GetValueOrDefault(i, UseHistory.Unknown);

    private string UsedOf(Item i) => UseCells.UsedIn(UseOf(i), From);

    private void ReadUses(Action show)
    {
        _show = () =>
        {
            _uses = Match(_x.Uses.ByApp!);
            show();
        };
        _x.Uses.Read(_useHost, _show);
    }

    private Dictionary<Item, UseHistory> Match(Dictionary<string, ItemUses> logs)
    {
        if (_kind != "Plugin")
        {
            return UseMatch.Items(_items, logs);
        }

        var parts = new Dictionary<Item, UseHistory>(ReferenceEqualityComparer.Instance);
        foreach (var kind in _x.S.Items.Where(i => i.Plugin != null && i.Kind is "Skill" or "Command" or "Agent").GroupBy(i => i.Kind))
        {
            foreach (var (i, use) in UseMatch.Items([.. kind], logs))
            {
                parts[i] = use;
            }
        }

        return UseMatch.Plugins(_items, parts, UseMatch.Servers(_x.S.Mcp, logs));
    }

    /// <summary>The list's card and rows drawn with the counts read now.</summary>
    private void ShowUses()
    {
        if (_x.Item != null || !OnUsage)
        {
            return;   // an item's page or the List tab was opened meanwhile
        }

        var host = _useHost;
        Avalonia.Threading.Dispatcher.UIThread.Post(() => host.Content = UseCard.List(_x, TotalNames, [.. _items.Select(i => (i.Name, _x.AppName(i.App), UseOf(i)))], ShowUses));   // after Busy has put its result in the same place
        _removeUnused?.IsVisible = Unused().Count > 0;
        Fill();
    }

    /// <summary>The names of the totals: they say what is counted, all uses or the items used.</summary>
    private (string Total, string Used, string NotUsed) TotalNames => _kind switch
    {
        "Skill" => (T.Get("uses.total.uses"), T.Get("uses.used.skills"), T.Get("uses.notUsed.skills")),
        "Plugin" => (T.Get("uses.total.uses"), T.Get("uses.used.plugins"), T.Get("uses.notUsed.plugins")),
        "Command" => (T.Get("uses.total.uses"), T.Get("uses.used.commands"), T.Get("uses.notUsed.commands")),
        _ => (T.Get("uses.total.runs"), T.Get("uses.used.agents"), T.Get("uses.notUsed.agents"))
    };

    private string CountWord => _kind == "Agent" ? "uses.runs" : "uses.uses";

    /// <summary>An item's own Usage tab: the card by project and the projects table.</summary>
    private ContentControl UsesOf(Item item)
    {
        var host = _useHost.Free();
        void Show() => Avalonia.Threading.Dispatcher.UIThread.Post(() => host.Content = OneItem(item, Show));
        ReadUses(Show);
        return host;
    }

    private StackPanel OneItem(Item item, Action changed)
    {
        var use = UseOf(item);
        var sp = new StackPanel { Spacing = Space.XL };
        if (!use.Known)
        {
            sp.Children.Add(UseCard.Framed(_x, Txt(T.Get("uses.unknown.tip"), TextSize.Description, false, Muted)));
            return sp;
        }

        var from = From;
        var today = UseCells.Today;
        var word = T.Get(CountWord);
        var projects = use.Uses.Where(u => u.Day >= from).GroupBy(u => u.Project, StringComparer.OrdinalIgnoreCase).Select(g => (Name: g.Key, Use: use with { Uses = [.. g] })).OrderByDescending(p => p.Use.Count(from)).ToList();
        sp.Children.Add(UseCard.Framed(_x, UseCard.Body(_x, changed,
            [(TotalNames.Total, UseCard.Number(use.Count(from), use.Estimate)), (T.Get("uses.lastUsed"), UseCells.LastUsed(use, Installed(item)).Text), (T.Get("uses.daysUsed"), use.Uses.Where(u => u.Day >= from).Select(u => u.Day).Distinct().Count().ToString("N0"))],
            [.. projects.Select(p => new UseCard.Series(p.Name, p.Use.PerDay(from, today)))], _x.Uses.Kept(item.App), today, use.Estimate)));
        if (projects.Count > 0)
        {
            sp.Children.Add(Section("folder", T.Get("usage.byProject"), Table.Build([Cols.Name(T.Get("projects.column.project")), UseCells.LastCol(T.Get("uses.lastUsed")), Cols.Count(word), Cols.Button()],
                projects.Select(p => new TableRow([Txt(p.Name, TextSize.TableCell), Txt(UseCard.Ago(p.Use.Last!.Value, today), TextSize.TableCell), Txt(UseCard.Number(p.Use.Count(from), use.Estimate), TextSize.TableCell), LastSession(item, p.Use)])))));
        }

        return sp;
    }

    /// <summary>Opens the last session that used it; nothing for days only the archive has.</summary>
    private Control LastSession(Item item, UseHistory use) =>
        use.Uses.Where(u => u.Session != "").MaxBy(u => u.Day) is { } last
            ? Btn(T.Get("uses.lastSession"), () => _x.OpenSession(item.App, last.Session))
            : new Panel();

    /// <summary>The day it came on this computer: a skill's or plugin's folder, a command's or agent's file.</summary>
    private static DateOnly? Installed(Item i) => UseCells.Installed(i.Kind == "Skill" ? Path.GetDirectoryName(i.Path) : i.Path);

    /// <summary>The skills "Remove unused" offers: always by 90 days, whatever the page shows, and only those that can be removed here.</summary>
    private List<Item> Unused() => [.. _items.Where(i => i.Kind == "Skill" && SkillManager.CannotRemove(i) == null && UseOf(i).Unused(UseCells.Today, Installed(i)))];
}
