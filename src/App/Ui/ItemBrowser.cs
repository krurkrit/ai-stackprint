// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// Full-width list of skills or plugins with search, app and level filters, row actions (open folder, copy path, remove),
/// and a page for the clicked row (<see cref="ItemDetail"/>). Used by the Skills, Plugins, Commands and Agents pages and the project page.
/// Keeps its search and filters while the app runs.
/// </summary>
internal partial class ItemBrowser
{
    private static readonly TimeSpan _typing = TimeSpan.FromMilliseconds(150);   // search waits this long after the last key
    private readonly Ctx _x;
    private readonly string _kind;
    private readonly DispatcherTimer _wait = new() { Interval = _typing };
    private readonly SkillFilter _filter;
    private readonly ItemDetail _detail;
    // Kept while the page is shown (rebuilt rows keep the box's focus and the list its place); new ones once it is left: see Leave
    private TextBox _search = null!;
    private ContentControl _table = null!;
    private string _q = "";
    private string _page = "";   // the view this list is shown on: a row's page hangs off it
    private List<Item> _items = [];
    private ItemSearch _index = new([]);
    private SearchQuery _query = SearchQuery.Empty;

    /// <summary>No App column: the page already names the one app of these items.</summary>
    public bool HideApp { get; set; }

    /// <param name="uses">With a Usage tab: how often each item was used (the list pages, not a project's or app's list).</param>
    public ItemBrowser(Ctx ctx, string kind, bool uses = false)
    {
        _x = ctx;
        _kind = kind;
        _showUses = uses;
        _detail = new ItemDetail(ctx) { Uses = uses ? UsesOf : null };
        _filter = new SkillFilter(kind, ctx.AppName, () => _q, Fill, () =>
        {
            _q = "";
            _search.Text = "";
        }, kind is "Plugin" or "Skill" ? UpdateStatusOf : null, kind is "Plugin" or "Skill" ? TagValues : null, uses ? UsedOf : null, () => OnUsage);
        _wait.Tick += (_, _) =>
        {
            _wait.Stop();
            Fill();
        };
        Leave();
    }

    /// <summary>
    /// The page was left: new controls for the next visit, so the old ones (and through them the whole old page) can be freed.
    /// Avalonia keeps a removed control linked to its old page's drawing tree, so a control kept in a field keeps that page in memory.
    /// </summary>
    public void Leave()
    {
        _wait.Stop();
        var search = _search = SearchBox(T.Get("library.search"));
        search.Text = _q;
        // search after a short pause in typing; the text set from _q is no change, and an old box says nothing
        search.TextChanged += (_, _) =>
        {
            if (search == _search && (search.Text ?? "") != _q)
            {
                _q = search.Text ?? "";
                _wait.Stop();
                _wait.Start();
            }
        };
        _table = new();
        _useHost = new();
        _removeUnused = null;
        _x.Uses.Forget(_show);
        _show = null;
        _filter.Leave();
        _detail.Leave();
    }

    /// <summary>Clears search and filters (another project opened).</summary>
    public void Reset()
    {
        _q = "";
        _search.Text = "";
        _filter.Reset();
    }

    /// <summary>Shows only one app's rows and/or rows matching a text (dashboard bars); other filters are cleared.</summary>
    public void Filter(string? app, string? query, string? level = null)
    {
        Reset();
        UseTabs.ToList(_x, _kind);   // a link from another page looks for the item itself
        if (app != null)
        {
            _filter.Bar.Only("filter.app", app);
        }

        if (level != null)
        {
            _filter.Bar.Only("filter.level", level);
        }

        _q = query ?? "";
        _search.Text = _q;
    }

    /// <summary>Between a page's view and the key of the item open on it.</summary>
    private const char At = '\u001f';

    /// <summary>What tells one item from another across scans (the fields of <see cref="Same"/>).</summary>
    public static string Key(Item i) => string.Join('\u001e', i.Kind, i.App, i.Level, i.Name, i.Path, i.Project);

    /// <summary>The view that shows <paramref name="i"/>'s page on top of <paramref name="page"/>'s list.</summary>
    public static string View(string page, Item i) => page + At + Key(i);

    /// <summary>A view as its page and, on an item's page, the item's key.</summary>
    public static (string Page, string? Item) Split(string view)
    {
        var at = view.IndexOf(At, StringComparison.Ordinal);
        return at < 0 ? (view, null) : (view[..at], view[(at + 1)..]);
    }

    /// <param name="top">Page header and any sections above the list.</param>
    /// <param name="items">The rows in scope (this kind only).</param>
    /// <param name="page">The view showing this list.</param>
    public Control Build(IEnumerable<Control> top, List<Item> items, string page)
    {
        _page = page;
        _items = items;
        _lock = null;
        _tools.Clear();
        _repos.Clear();   // a rescan: an update may have moved a clone
        if (_x.Item is { } key)
        {
            return ItemPage(key);
        }

        _index = new ItemSearch(items.OrderBy(i => i.Name, StringComparer.OrdinalIgnoreCase), ItemAuthor.For(_x.S.Items), Tagged ? TagsOf : null);   // lower-case text made once per scan, not per key
        var list = new StackPanel
        {
            Spacing = Space.XL,
            Margin = new Thickness(Space.Page, Space.XXXL, Space.Page, Space.XXL)
        };
        list.Children.AddRange(top);
        if (_showUses)
        {
            list.Children.Add(UseTabs.Build(_x, _kind, FillBody));
        }
        else
        {
            FillBody(list);
        }

        return new ScrollViewer { Content = list };
    }

    /// <summary>What is under the page's title (and tabs): on the Usage tab the chart first, then the search with its menus, and the list.</summary>
    private void FillBody(StackPanel body)
    {
        _removeUnused = null;
        if (OnUsage)
        {
            body.Children.Add(_useHost.Free());
            _removeUnused = _kind == "Skill" ? Btn(T.Get("uses.remove"), () => AppActions.RemoveUnused(_x, Unused())).With(b => b.IsVisible = false) : null;
        }

        body.Children.Add(_filter.Bar.Build(_search, SearchHelp.Button(), _removeUnused));
        body.Children.Add(Card(_table.Free()));
        Fill();
        if (OnUsage)
        {
            ReadUses(ShowUses);
        }
    }

    private Control ItemPage(string key)
    {
        var page = _page;   // a local, so the lambda holds no control of the list
        var x = _x;
        x.Escape = () =>
        {
            x.Go(page);
            return true;
        };
        var parent = page.StartsWith("Project:", StringComparison.Ordinal) ? Ctx.ProjectName(page["Project:".Length..]) : LibraryView.Title(_kind);
        if (_items.FirstOrDefault(i => Key(i) == key) is { } item)
        {
            return _detail.Build(item, parent, page);
        }

        return Page(H1(parent, page, T.Get("library.notFound")), Txt(T.Get(_kind switch
        {
            "Plugin" => "library.plugins.gone",
            "Skill" => "library.skills.gone",
            "Command" => "library.commands.gone",
            _ => "library.agents.gone"
        }), TextSize.Body, false, Muted));
    }
}
