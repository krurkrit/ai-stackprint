// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// The page of one skill, plugin, command or agent: a Details tab with everything known about it, and a Content tab with the open file beside the list of files.
/// SKILL.md (or a plugin's README) is rendered; links to files inside the folder open here, with Back; links that leave the folder ask first.
/// </summary>
internal partial class ItemDetail(Ctx x)
{
    private enum Tab { Details, Content, Usage }

    /// <summary>What the Usage tab shows; null: no such tab.</summary>
    public Func<Item, Control>? Uses { get; init; }

    private Item? _item;
    private string? _file;                                 // file shown; null = the item's main file
    private readonly Stack<string?> _back = new();
    private ScrollViewer _scroll = new();                  // the page: kept while the same item shows, so its scroll position holds
    private readonly ContentControl _content = new();
    private bool _raw;
    private Tab _tab;
    private ContentControl _host = new();
    private string _parent = "";                           // the list this page was opened from: its title and view
    private string _parentView = "";

    /// <summary>The page was left: a new host, so nothing here keeps the old page in memory.</summary>
    public void Leave()
    {
        _host = new();
        _scroll = NewPage();
        _side = null;
        _tree = null;
        _content.Content = null;
    }

    /// <summary>A row was clicked: on a list's Usage tab, the item opens on its own Usage tab; else on Details, or the tab it was left on when it is the same item.</summary>
    public void OpenFrom(bool usage) => _next = usage;

    private bool? _next;

    public Control Build(Item item, string parent, string parentView)
    {
        if (_item == null || !ItemBrowser.Same(_item, item))
        {
            _file = null;
            _back.Clear();
            _scroll = NewPage();
            _tab = Tab.Details;
            _raw = false;
            _openFolders.Clear();
            _item = item;   // Reveal reads it
            Reveal(MainFile);
        }   // a rescan keeps the open file

        if (_next is { } usage)
        {
            _tab = usage ? Tab.Usage : _tab == Tab.Usage ? Tab.Details : _tab;
            _next = null;
        }

        _item = item;
        _parent = parent;
        _parentView = parentView;
        Render();
        return _host.Free();
    }

    private Item It => _item!;
    private bool HasFolder => It.Kind is "Skill" or "Plugin";   // a command or agent is one file among its neighbours

    private string Root => It.Kind == "Plugin" ? It.Path : Path.GetDirectoryName(It.Path) ?? It.Path;

    /// <summary>Skill: its .md. Plugin: README.md, else its manifest.</summary>
    private string? MainFile => It.Kind != "Plugin" ? It.Path
        : new[] { "README.md", "readme.md", Path.Combine(".claude-plugin", "plugin.json") }.Select(f => Path.Combine(Root, f)).FirstOrDefault(File.Exists);

    private string? Current => _file ?? MainFile;

    private void Render()
    {
        // Tabs, as on the Models page; they hold no content (what is below is rebuilt for the chosen one), so only the tab strip shows
        var tabs = new TabControl
        {
            ItemsSource = new[] { "item.tab.details", "item.tab.content", "item.tab.usage" }.Take(Uses == null ? 2 : 3).Select(id => new TabItem { Header = T.Get(id) }).ToList(),
            SelectedIndex = (int)_tab
        };
        tabs.SelectionChanged += (_, e) =>
        {
            if (e.Source == tabs && tabs.SelectedIndex != (int)_tab)
            {
                _tab = (Tab)tabs.SelectedIndex;
                Render();
            }
        };
        Control body;
        if (_tab == Tab.Content)
        {
            RenderContent();
            body = Card(_content.Free());
        }
        else if (_tab == Tab.Usage && Uses != null)
        {
            body = Uses(It);
        }
        else
        {
            body = Card(Meta());
        }

        _scroll.Content = new StackPanel
        {
            Spacing = Space.XL,
            Margin = new Thickness(Space.Page, Space.XXXL, Space.Page, Space.XXL),
            Children = { Header(), tabs, body }
        };
        _host.Content = _scroll.Free();
    }

    private StackPanel Header()
    {
        var d = x.S.Def(It.App);
        var chips = new WrapPanel
        {
            ItemSpacing = Space.M,
            LineSpacing = Space.S,
            Children = { AppLink(x, It.App, It.Source, strong: true), Chip(AppDetailView.LevelLabel(It)) }   // the big logo and the title's list name say the rest
        };
        if (It.Version != null)
        {
            chips.Children.Add(Chip(It.Version));
        }

        var actions = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = Space.M,
            VerticalAlignment = VerticalAlignment.Top,
            Children =
            {
                Btn(T.Get("common.openFolder"), () => PathUtil.OpenFolder(It.Path), false, "folder_open"),
                Btn(T.Get("library.copyPath"), () => Toast.Copy(x.Owner, It.Path), false, "copy")
            }
        };
        if (SkillUpdate() is { } update)
        {
            actions.Children.Insert(0, update);
        }

        if (RemoveAction() is { } remove)
        {
            actions.Children.Add(DangerBtn(T.Get("item.remove"), remove, "delete").With(b => ToolTip.SetTip(b, It.Kind == "Plugin" ? T.Get("library.removePlugin") : T.Get("library.removeSkill"))));
        }

        var title = new StackPanel
        {
            Spacing = Space.M,
            VerticalAlignment = VerticalAlignment.Center,
            Children = { H1(_parent, _parentView, It.Name), chips }
        };
        var top = new DockPanel();
        DockPanel.SetDock(actions, Dock.Right);
        top.Children.Add(actions);
        top.Children.Add(new DockPanel
        {
            Children =
            {
                AppLogo(d?.Logo, d?.Category ?? "custom", Sizes.LogoXL).With(l =>
                {
                    DockPanel.SetDock(l, Dock.Left);
                    l.Margin = new Thickness(0, 0, Space.L, 0);
                }),
                title
            }
        });

        return new StackPanel { Children = { top } };
    }

    private Action? RemoveAction()
    {
        if (It.Kind == "Skill" && SkillManager.CannotRemove(It) == null)
        {
            return () => AppActions.RemoveSkill(x, It);
        }

        if (It.Kind == "Plugin" && x.S.Def(It.App) is { PluginCommands: not null } d)
        {
            return () => AppActions.RemovePlugin(x, d, It);
        }

        return null;
    }

    /// <summary>The details as a table of one column, a row a fact, label beside value: the description, who can start it, front matter, where it is, size, then your tags, contents and checks.</summary>
    private StackPanel Meta()
    {
        var sp = new StackPanel { Spacing = Space.L };
        SkillDoc? doc = null;
        if (It.Kind != "Plugin")
        {
            try { doc = SkillDoc.Read(It.Path); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { sp.Children.Add(Txt(T.Get("item.cannotRead", ("error", e.Message)), TextSize.Description, false, Muted)); }
        }

        var kv = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions($"{Widths.LabelS},*"),
            ColumnSpacing = Space.L
        };
        void Add(string k, Control v)
        {
            kv.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            var r = kv.RowDefinitions.Count - 1;
            if (r > 0)
            {
                var divider = new Border { BorderThickness = new Thickness(0, Space.Hair, 0, 0) }.Themed(Border.BorderBrushProperty, BorderKey);
                Grid.SetRow(divider, r);
                Grid.SetColumnSpan(divider, 2);
                kv.Children.Add(divider);
            }

            var a = Txt(k, TextSize.Description, false, Muted);
            a.Margin = new Thickness(0, Space.M);
            v.Margin = new Thickness(0, Space.M);
            a.VerticalAlignment = v is WrapPanel { Name: TagUi.Row } ? VerticalAlignment.Center : VerticalAlignment.Top;
            Grid.SetRow(a, r);
            Grid.SetRow(v, r);
            Grid.SetColumn(v, 1);
            kv.Children.Add(a);
            kv.Children.Add(v);
        }
        void AddText(string k, string? v) { if (!string.IsNullOrWhiteSpace(v)) { Add(k, Sel(v, TextSize.Description)); } }
        AddText(T.Get("item.description"), It.Description);
        if (It.LevelLabel != null)
        {
            AddText(T.Get("item.appWord"), It.LevelLabel);
        }

        if (It.Kind == "Skill")
        {
            Add(T.Get("filter.invokedBy"), AppDetailView.InvokeCell(It));
            AddText(T.Get("filter.from"), AppDetailView.From(It));
            foreach (var (k, v) in SkillSource())
            {
                Add(k, v);
            }
        }
        AddText(T.Get("item.plugin"), It.Kind == "Skill" ? null : It.Plugin);   // a skill's From row names it
        AddText(T.Get("item.scope"), It.Kind == "Plugin" ? It.Scope : null);
        AddText(T.Get("item.author"), It.Author);
        AddText(T.Get("item.keywords"), It.Keywords.Count == 0 ? null : string.Join(", ", It.Keywords));
        if (doc != null)
        {
            foreach (var (k, v) in doc.Front.Where(f => f.Value != "" && f.Key is not ("name" or "description" or "author" or "metadata.author")
                && !(f.Value == It.Version && f.Key is "version" or "metadata.version")))   // the header has it
            {
                AddText(Label(k), v);
            }
        }

        Add(T.Get("column.path"), ItemBrowser.PathCell(It.Path));
        if (doc != null && It.Kind == "Skill")
        {
            var chars = doc.Body.Length;
            AddText(T.Get("item.size"), T.Get("item.size.text", ("chars", chars.ToString("N0")), ("tokens", (chars / 4).ToString("N0")), ("lines", doc.Lines.ToString("N0"))));
            AddText(T.Get("item.inContext"), T.Get("item.inContext.text"));
        }
        sp.Children.Add(kv);

        if (It.Kind is "Skill" or "Plugin")
        {
            Add(T.Get("tags.menu"), TagUi.Editor(x, Tags.Key(It), Render));
        }

        if (It.Kind == "Plugin" && Contents() is { } contents)
        {
            Add(T.Get("item.contains"), contents);
        }

        var dup = x.S.Items.Where(i => i.Kind == It.Kind && i.Name == It.Name && !ItemBrowser.Same(i, It)).Select(i => $"{Levels.Name(i.Level)} ({i.Source})").Distinct().ToList();
        var findings = doc != null && It.Kind == "Skill" ? SkillCheck.Check(It.Path, doc) : [];
        if (dup.Count > 0)
        {
            findings.Insert(0, new Finding(Phrase.Of("item.sameName", ("places", string.Join(", ", dup))), false));
        }

        if (findings.Count > 0)
        {
            Add(T.Get("item.checks"), Findings(findings));
        }

        return sp;
    }
}
