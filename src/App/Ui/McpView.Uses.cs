// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>The Usage tab of the Servers page: how often each server's tools were called.</summary>
internal partial class McpView
{
    private const string UsePage = "Mcp";

    private readonly HashSet<string> _offUsed = [];
    private ContentControl _useHost = new();
    private Dictionary<McpServer, UseHistory> _uses = [];
    private Action? _show;

    private bool OnUsage => UseTabs.OnUsage(x, UsePage);

    private UseHistory UseOf(McpServer s) => _uses.GetValueOrDefault(s, UseHistory.Unknown);

    private void LeaveUses()
    {
        x.Uses.Forget(_show);
        _show = null;
        _useHost = new();
    }

    /// <summary>What is under the tabs: on Usage the chart first, then the search with its menus, and the list.</summary>
    private void FillBody(StackPanel body)
    {
        if (OnUsage)
        {
            body.Children.Add(_useHost.Free());
        }

        body.Children.Add(Bar().Build(_box!));
        body.Children.Add(_table.Free());
        Fill();
        if (OnUsage)
        {
            _show = () =>
            {
                _uses = UseMatch.Servers(x.S.Mcp, x.Uses.ByApp!);
                ShowUses();
            };
            x.Uses.Read(_useHost, _show);
        }
    }

    private void ShowUses()
    {
        if (!OnUsage)
        {
            return;   // List was opened meanwhile
        }

        var host = _useHost;
        Avalonia.Threading.Dispatcher.UIThread.Post(() => host.Content = UseCard.List(x, (T.Get("uses.total.calls"), T.Get("uses.used.servers"), T.Get("uses.notUsed.servers")), [.. x.S.Mcp.Select(s => (s.Name, AppName(s), UseOf(s)))], ShowUses));   // after Busy has put its result in the same place
        Fill();
    }

    private void FillUses(List<McpServer> shown)
    {
        var from = UseCells.From(x);
        var read = x.Uses.ByApp != null;
        var shared = UseCells.Shared(x.S.Mcp.Select(s => s.Name));
        var rows = (_query == "" ? shown.OrderByDescending(s => UseOf(s).Count(from)).ThenByDescending(s => UseOf(s).Known) : shown.AsEnumerable()).Select(s =>
        {
            var use = UseOf(s);
            var tools = use.Uses.Where(u => u.Day >= from).Select(u => u.Name).Distinct(StringComparer.Ordinal).Select(n => n[(n.IndexOf('/') + 1)..]).Order(StringComparer.Ordinal).ToList();
            return new TableRow(
            [
                TagUi.WithTags(Table.NameDesc(s.Name, shared.Contains(s.Name) ? UseCells.Place(x, s.Apps, s.Project, s.Level) : ""), Tags.Of(x.S.Tags, Tags.Key(s))),
                !read ? new Panel() : tools.Count == 0 ? UseCells.None() : Txt(tools.Count.ToString("N0"), TextSize.TableCell).With(t => ToolTip.SetTip(t, string.Join("\n", tools))),
                UseCells.Last(read, use, null),
                UseCells.Trend(use, from),
                UseCells.Count(read, use, from)
            ], Menu: () => TagUi.Menu(x, Tags.Key(s), Fill));
        });
        _table.Content = TableSurface(Table.Build([Cols.Name(), Cols.Count(T.Get("uses.toolsUsed")), UseCells.LastCol(T.Get("uses.lastUsed")), UseCells.TrendCol(), Cols.Count(T.Get("uses.calls"))], rows,
            x.S.Mcp.Count == 0 ? T.Get("servers.empty") : T.Get("common.noMatch")));
    }
}
