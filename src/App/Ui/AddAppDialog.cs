// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// Lets the user register an app AI Stackprint does not know, laid out like its entry in apps.json: name, category, the config folder that
/// detects it, then one section per list (skills, configs, commands, agents, logs) with a row per path. The config folder is looked into
/// (<see cref="AppFolderProbe"/>) and what it holds is filled in as rows the user can change, remove or add to.
/// </summary>
internal partial class AddAppDialog : Window
{
    private static readonly TimeSpan TypingPause = TimeSpan.FromMilliseconds(250);

    private static (string Title, string Hint, string Example) About(string list) => list switch
    {
        "skills" => (T.Get("addApp.skills"), T.Get("addApp.skills.hint"), "~/.myapp/skills"),
        "configs" => (T.Get("addApp.configs"), T.Get("addApp.configs.hint"), "~/.myapp/AGENTS.md"),
        "commands" => (T.Get("addApp.commands"), T.Get("addApp.commands.hint"), ".myapp/commands"),
        "agents" => (T.Get("addApp.agents"), T.Get("addApp.agents.hint"), "~/.myapp/agents"),
        "logs" => (T.Get("addApp.logs"), T.Get("addApp.logs.hint"), "~/.myapp/logs"),
        _ => (list, "", "")
    };

    private readonly TextBox _name = new() { PlaceholderText = T.Get("common.example", ("value", "My Agent")) };
    private readonly TextBox _folder = new() { PlaceholderText = T.Get("common.example", ("value", "~/.myapp")) };
    private readonly TextBlock _status = Txt("", TextSize.Description, false, Muted);
    private readonly TextBlock _refused = Txt("", TextSize.Description, false, ErrorKey).With(t => t.IsVisible = false);
    private readonly ComboBox _cat = new()
    {
        ItemTemplate = Shown(AppCategories.One),
        ItemsSource = AppCategories.Order,   // the same kinds, A to Z, as the Category menu and help on the Apps page
        SelectedItem = "agent",              // most new tools are agents
        HorizontalAlignment = HorizontalAlignment.Stretch
    };

    private readonly Dictionary<string, StackPanel> _lists = [];
    private readonly List<EntryRow> _rows = [];
    private int _look;

    /// <summary>One row: the entry's controls, and whether it was filled in from the folder (replaced when the folder changes) or by the user.</summary>
    private sealed class EntryRow(string list, TextBox path, ComboBox level, ComboBox? kind, Control view)
    {
        public string List { get; } = list;
        public TextBox Path { get; } = path;
        public ComboBox Level { get; } = level;
        public ComboBox? Kind { get; } = kind;
        public Control View { get; } = view;
        public bool Found { get; set; }

        public AppEntry Entry => new(List, Path.Text ?? "", Level.SelectedItem as string ?? "User", Kind?.SelectedItem as string ?? "");
    }

    public AddAppDialog()
    {
        var browse = Btn(T.Get("addApp.browse"), () => Fire.Forget(BrowseAsync()));
        var ok = Btn(T.Get("common.save"), Save, true);
        ok.IsDefault = true;
        _folder.PropertyChanged += (_, e) =>
        {
            if (e.Property == TextBox.TextProperty)
            {
                Look(_folder.Text ?? "");   // typed, pasted, or picked with Browse
            }
        };

        var form = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions($"{Widths.LabelS},*"),
            ColumnSpacing = Space.M,
            RowSpacing = Space.M
        };
        AddRow(form, T.Get("column.name"), _name);
        AddRow(form, T.Get("filter.category"), _cat);
        AddRow(form, T.Get("addApp.folder"), new StackPanel
        {
            Spacing = Space.XS,
            Children =
            {
                new Grid
                {
                    ColumnDefinitions = new ColumnDefinitions("*,Auto"),
                    ColumnSpacing = Space.M,
                    Children = { _folder, browse.With(b => Grid.SetColumn(b, 1)) }
                },
                _status
            }
        });

        var sections = new StackPanel { Spacing = Space.L };
        foreach (var list in AppFolderProbe.Lists)
        {
            sections.Children.Add(Section(list));
        }

        ShowStatus();
        var body = new StackPanel
        {
            Spacing = Space.L,
            Children =
            {
                form,
                new ScrollViewer
                {
                    MaxHeight = Heights.Viewer,
                    Content = sections
                },
                _refused,
                Txt(T.Get("addApp.note"), TextSize.Description, false, Muted)
                    .With(t => t.TextWrapping = TextWrapping.Wrap)
            }
        };
        Dialogs.Chrome(this, null, T.Get("addApp.title"), body, Widths.DialogL, Btn(T.Get("common.cancel"), () => Close(null)).With(b => b.IsCancel = true), ok);
    }

    /// <summary>Every row with a path, in apps.json order.</summary>
    internal IReadOnlyList<AppEntry> Entries => [.. AppFolderProbe.Lists.SelectMany(l => _rows.Where(r => r.List == l)).Select(r => r.Entry).Where(e => e.Path.Trim() != "")];

    private static void AddRow(Grid form, string label, Control input)
    {
        var row = form.RowDefinitions.Count;
        form.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        var text = Txt(label, TextSize.Description).With(t => t.VerticalAlignment = VerticalAlignment.Top);
        text.Margin = new Avalonia.Thickness(0, Space.S, 0, 0);   // level with the text in the box beside it
        Grid.SetRow(text, row);
        Grid.SetRow(input, row);
        Grid.SetColumn(input, 1);
        form.Children.Add(text);
        form.Children.Add(input);
    }

    /// <summary>A list's heading (its name and its apps.json key), Add, its rows and what goes in it.</summary>
    private Control Section(string list)
    {
        var (title, hint, _) = About(list);
        var rows = new StackPanel { Spacing = Space.S };
        _lists[list] = rows;
        var add = Btn(T.Get("common.add"), () => AddEntry(new AppEntry(list, "", "User", list == "configs" ? "instructions" : ""), false).Path.Focus(), icon: "add");
        var head = new DockPanel();
        DockPanel.SetDock(add, Dock.Right);
        head.Children.Add(add);
        head.Children.Add(Row(Txt(title, TextSize.Badge, true), Txt($"\"{list}\"", TextSize.Description, false, Muted)).With(r => r.VerticalAlignment = VerticalAlignment.Center));
        return new StackPanel
        {
            Spacing = Space.XS,
            Children = { head, Txt(hint, TextSize.Description, false, Muted), rows }
        };
    }

    private EntryRow AddEntry(AppEntry e, bool found)
    {
        var path = new TextBox
        {
            Text = e.Path,
            PlaceholderText = T.Get("common.example", ("value", About(e.List).Example))
        };
        var level = new ComboBox
        {
            ItemTemplate = Shown(Levels.Name),
            ItemsSource = Levels.Order,
            SelectedItem = e.Level,
            Width = Widths.FieldS
        };
        var kind = e.List == "configs" ? new ComboBox
        {
            ItemsSource = AppFolderProbe.ConfigKinds,
            SelectedItem = e.Kind == "" ? "instructions" : e.Kind,
            Width = Widths.FieldS
        } : null;
        var grid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto,Auto"),
            ColumnSpacing = Space.S
        };
        EntryRow? row = null;
        var remove = IconBtn("delete", T.Get("item.remove"), () => Fire.Forget(RemoveAsync()), danger: true);
        async Task RemoveAsync()
        {
            _rows.Remove(row!);
            await Motion.Remove(grid);   // closes up before it goes
            _lists[e.List].Children.Remove(grid);
        }

        grid.Children.Add(path);
        grid.Children.Add(level.With(c => Grid.SetColumn(c, 1)));
        if (kind != null)
        {
            grid.Children.Add(kind.With(c => Grid.SetColumn(c, 2)));
        }

        grid.Children.Add(remove.With(b => Grid.SetColumn(b, 3)));
        row = new EntryRow(e.List, path, level, kind, grid) { Found = found };
        path.PropertyChanged += (_, a) =>
        {
            if (a.Property == TextBox.TextProperty)
            {
                row.Found = false;   // changed by the user: kept when the folder changes
            }
        };
        _rows.Add(row);
        _lists[e.List].Children.Add(grid);
        return row;
    }

}
