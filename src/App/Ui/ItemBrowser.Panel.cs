// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

internal partial class ItemBrowser
{
    private void Pick(Item i)
    {
        _detail.OpenFrom(OnUsage);
        _x.Go(View(_page, i));
    }

    /// <summary>The same skill or plugin across scans. Records compare lists by reference, so a rescan would make every item look new.</summary>
    public static bool Same(Item a, Item b) => a.Kind == b.Kind && a.App == b.App && a.Level == b.Level && a.Name == b.Name && a.Path == b.Path && a.Project == b.Project;

    private void Fill()
    {
        _wait.Stop();
        _query = SearchQuery.Parse(_q);
        var shown = _filter.Apply([.. _index.Find(_query)], _items);   // best matches first
        if (OnUsage && _q.Trim() == "")
        {
            var from = From;
            shown = [.. shown.OrderByDescending(i => UseOf(i).Count(from)).ThenByDescending(i => UseOf(i).Known)];   // the most used first, then by name
        }

        if (OnUsage)
        {
            var (useCols, cells) = UseColumns();
            _table.Content = Table.Virtual(useCols, _filter.RowMakers(shown, i => new([.. cells.Select(c => c(i))], () => Pick(i), Menu: Tagged ? () => TagUi.Menu(_x, Tags.Key(i), TagsChanged) : null), useCols.Length, Fill), NothingShown);
            return;
        }

        var buttons = _kind is "Skill" or "Plugin" && shown.Any(i => UpdateOf(i) is { Available: true }) ? Cols.ActionsUpdate() : Cols.Actions();

        // minimums fit the narrowest window (900 px): Path gives way first
        var cols = _kind switch
        {
            "Plugin" => new[] { Cols.Name(NameHead), Cols.App(), Cols.Level(), Cols.Version(), Cols.Path(), buttons },
            "Skill" => [Cols.Name(NameHead), Cols.App(), Cols.Level(), Cols.Type(T.Get("filter.invokedBy"), HeaderHelp.InvokedBy), Cols.Source(), .. ShowVersions ? [Cols.Version()] : Array.Empty<Col>(), Cols.Path(), buttons],
            _ => [Cols.Name(NameHead), Cols.App(), Cols.Level(), Cols.Path(), Cols.Actions()]   // Command, Agent
        };
        if (HideApp)
        {
            cols = [cols[0], .. cols[2..]];
        }

        _table.Content = Table.Virtual(cols, _filter.RowMakers(shown, Row, cols.Length, Fill),
            NothingShown);
    }

    /// <summary>The head of the name column.</summary>
    private string NameHead => T.Get(_kind switch
    {
        "Plugin" => "library.column.plugin",
        "Skill" => "library.column.skill",
        "Command" => "library.column.command",
        _ => "library.column.agent"
    });

    private string NothingShown => T.Get(_items.Count > 0 ? "common.noMatch" : _kind switch
    {
        "Plugin" => "library.plugins.none",
        "Skill" => "library.skills.none",
        "Command" => "library.commands.none",
        _ => "library.agents.none"
    });

    /// <summary>Skills and plugins take your tags (commands and agents do not).</summary>
    private bool Tagged => _kind is "Skill" or "Plugin";

    // methods, not lambdas: a lambda here shares its closure with the page's controls, and the search index would keep the old page alive
    private IReadOnlyList<string> TagsOf(Item i) => Tags.Of(_x.S.Tags, Tags.Key(i));

    private IEnumerable<string> TagValues(Item i) => Tags.FilterValues(_x.S.Tags, Tags.Key(i));

    /// <summary>A tag was added or removed: the list shows it.</summary>
    private void TagsChanged() => Fill();

    /// <summary>The Skills page shows a Version column only while the update check is on: a skill has no version of its own.</summary>
    private bool ShowVersions => _x.S.Settings.CheckItemUpdates;

    private TableRow Row(Item i)
    {
        var name = Table.NameDesc(i.Name, i.Description, marks: _query);
        List<Control> cells = [Tagged ? TagUi.WithTags(name, Tags.Of(_x.S.Tags, Tags.Key(i))) : name, ItemDetail.AppLink(_x, i.App, i.Source), AppDetailView.LevelCell(i)];
        if (_kind == "Plugin")
        {
            cells.Add(VersionCell(i));
        }
        else if (_kind == "Skill")
        {
            cells.Add(AppDetailView.InvokeCell(i));
            cells.Add(SourceCell(i));
            if (ShowVersions)
            {
                cells.Add(VersionCell(i));
            }
        }

        if (HideApp)
        {
            cells.RemoveAt(1);
        }

        cells.Add(PathCell(i.Path));
        cells.Add(Actions(i));
        return new([.. cells], () => Pick(i), Menu: Tagged ? () => TagUi.Menu(_x, Tags.Key(i), TagsChanged) : null);
    }

    /// <summary>Open folder and copy path at the left of the cell; remove (when allowed) at the right edge, so it always sits in the same place.</summary>
    private Grid Actions(Item i)
    {
        var sp = (StackPanel)W.Row(IconBtn("folder_open", T.Get("common.openFolder"), () => PathUtil.OpenFolder(i.Path)), IconBtn("copy", T.Get("library.copyPath"), () => Toast.Copy(_x.Owner, i.Path)));
        sp.Spacing = 0;
        var g = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch };
        g.Children.Add(sp);
        Button? remove = null;
        if (i.Kind == "Skill" && SkillManager.CannotRemove(i) == null)
        {
            remove = IconBtn("delete", T.Get("library.removeSkill"), () => AppActions.RemoveSkill(_x, i));
        }
        else if (i.Kind == "Plugin" && _x.S.Def(i.App) is { PluginCommands: not null } d)
        {
            remove = IconBtn("delete", T.Get("library.removePlugin"), () => AppActions.RemovePlugin(_x, d, i));
        }

        if (remove != null)
        {
            Grid.SetColumn(remove, 2);
            g.Children.Add(remove);
        }

        if (UpdateButton(i) is { } update)
        {
            update.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right;
            Grid.SetColumn(update, 1);
            g.Children.Add(update);
        }

        return g;
    }

    /// <summary>
    /// A path (or other text) that wraps only between folders: a break is allowed after each separator, never inside a name ("release-" / "notes",
    /// "settings.jso" / "n") and never after a drive letter, which left "C:" alone on the first line.
    /// </summary>
    public static string Breakable(string path)
    {
        const string Break = "\u200B", Join = "\u2060", HardSpace = "\u00A0";
        var text = path.Replace("-", "-" + Join).Replace(" ", HardSpace)
            .Replace("\\", "\\" + Break).Replace("/", "/" + Break);
        return text.Length > 2 && text[1] == ':' ? text.Insert(2, Join) : text;
    }

    /// <summary>The whole path, wrapped, never cut: the folder part muted, the name part (skill folder + file) in the emphasis weight.</summary>
    public static Control PathCell(string path)
    {
        var sep = Path.DirectorySeparatorChar;
        var parts = path.TrimEnd(sep).Split(sep);
        var keep = parts.Length >= 2 && parts[^1].Equals("SKILL.md", StringComparison.OrdinalIgnoreCase) ? 2 : 1;
        var head = Breakable(string.Join(sep, parts[..^keep]) + (parts.Length > keep ? sep.ToString() : ""));

        var tb = new TextBlock
        {
            FontFamily = PathFont,
            FontSize = Size(TextSize.Description),
            TextWrapping = Avalonia.Media.TextWrapping.Wrap,
            MaxLines = 4,
            TextTrimming = Avalonia.Media.TextTrimming.CharacterEllipsis
        }   /* a squeezed column (narrow window) would otherwise wrap a letter per line; the tooltip has the full path */.Themed(TextBlock.ForegroundProperty, Text);
        tb.Inlines =
        [
            new Run(head).With(r => r.Bind(TextElement.ForegroundProperty, tb.GetResourceObservable(Muted))),
            new Run(Breakable(string.Join(sep, parts[^keep..]))) { FontWeight = Emphasis }
        ];
        ToolTip.SetTip(tb, path);
        return tb;
    }
}
