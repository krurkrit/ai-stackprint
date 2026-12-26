// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// Your own tags in the lists (<see cref="Tags"/>): small outlined labels under a name (square corners, no color, not a button), a row's right-click
/// menu (Tags ›: tick a tag, or New tag…) and the detail panel's editor. Every change is saved at once (<see cref="TagStore"/>).
/// </summary>
internal static class TagUi
{
    /// <summary>A value of a Tag filter as shown: your tag as it is, <see cref="Tags.NoTag"/> by its text.</summary>
    public static string Name(string tag) => tag == Tags.NoTag ? T.Get("tags.none") : tag;

    /// <summary>The labels, or null when there are none.</summary>
    public static Control? Labels(IReadOnlyList<string> tags)
    {
        if (tags.Count == 0)
        {
            return null;
        }

        var wrap = new WrapPanel { ItemSpacing = Space.XS, LineSpacing = Space.XS };
        foreach (var t in tags)
        {
            wrap.Children.Add(Label(Txt(t, TextSize.Description, false, Muted)));
        }

        return wrap;
    }

    /// <summary>A name cell with its tags under it.</summary>
    public static Control WithTags(Control name, IReadOnlyList<string> tags) =>
        Labels(tags) is { } labels ? new StackPanel { Spacing = Space.XS, Children = { name, labels } } : name;

    /// <summary>A row's right-click menu: Tags › each of your tags to tick, then New tag….</summary>
    public static ContextMenu Menu(Ctx x, string key, Action changed)
    {
        var sub = new MenuItem { Header = T.Get("tags.menu"), Icon = Icon("tag", IconSize.S) };
        foreach (var item in Items(x, key, changed))
        {
            sub.Items.Add(item);
        }

        return new ContextMenu { Items = { sub } };
    }

    /// <summary>The same choices straight away, for a Tags button (a project's page).</summary>
    public static ContextMenu ButtonMenu(Ctx x, string key, Action changed)
    {
        var menu = new ContextMenu();
        foreach (var item in Items(x, key, changed))
        {
            menu.Items.Add(item);
        }

        return menu;
    }

    private static List<Control> Items(Ctx x, string key, Action changed)
    {
        var sub = new List<Control>();
        var mine = Tags.Of(x.S.Tags, key);
        foreach (var (tag, _) in Tags.All(x.S.Tags))
        {
            var on = mine.Contains(tag, StringComparer.OrdinalIgnoreCase);
            var item = new MenuItem { Header = tag, ToggleType = MenuItemToggleType.CheckBox, IsChecked = on };
            item.Click += (_, _) => Change(x, () => Tags.Set(x.S.Tags, key, tag, !on), changed);
            sub.Add(item);
        }

        if (sub.Count > 0)
        {
            sub.Add(new Separator());
        }

        var add = new MenuItem { Header = T.Get("tags.new"), Icon = Icon("add", IconSize.S) };
        add.Click += async (_, _) =>
        {
            if (await Dialogs.Text(x.Owner, T.Get("tags.new.title"), T.Get("tags.new.intro"), "", T.Get("common.add")) is { } t)
            {
                Change(x, () => Tags.Set(x.S.Tags, key, t, true), changed);
            }
        };
        sub.Add(add);
        return sub;
    }

    /// <summary>The item page's Tags (the page labels the row): each tag with ×, and a box that suggests your other tags; Enter adds what is typed.</summary>
    /// <summary>The editor's name in the tree: a page with labeled rows centers its label beside it.</summary>
    public const string Row = "tag-editor";

    public static Control Editor(Ctx x, string key, Action changed)
    {
        var mine = Tags.Of(x.S.Tags, key).ToList();
        var panel = new WrapPanel { Name = Row, ItemSpacing = Space.M, LineSpacing = Space.S };   // chips, box and caption on one line
        if (mine.Count > 0)
        {
            var chips = new WrapPanel { ItemSpacing = Space.XS, LineSpacing = Space.XS };
            foreach (var tag in mine)
            {
                var remove = IconBtn("dismiss", T.Get("tags.remove", ("tag", tag)), () => Change(x, () => Tags.Set(x.S.Tags, key, tag, false), changed));
                remove.Padding = new Thickness(Space.XS);   // a small ×: the chip stays the height of a label
                var row = (StackPanel)W.Row(Txt(tag, TextSize.Description).With(t => t.VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center), remove);
                row.Spacing = Space.XXS;
                chips.Children.Add(Label(row));
            }

            panel.Children.Add(chips);
        }

        var box = new AutoCompleteBox
        {
            PlaceholderText = T.Get("tags.add"),
            ItemsSource = Tags.All(x.S.Tags).Select(t => t.Tag).Where(t => !mine.Contains(t, StringComparer.OrdinalIgnoreCase)).ToList(),
            FilterMode = AutoCompleteFilterMode.ContainsOrdinal,
            MinimumPrefixLength = 1,
            Width = Widths.Field,
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left
        };
        void Add()
        {
            if (Tags.Clean(box.Text) is { } t)
            {
                Change(x, () => Tags.Set(x.S.Tags, key, t, true), changed);
            }
        }

        box.DropDownClosed += (_, _) =>
        {
            if (box.SelectedItem is string picked && picked == box.Text)
            {
                Add();   // a suggestion picked (a click, or the arrows then Enter); moving through the list adds nothing
            }
        };
        box.KeyUp += (_, e) =>
        {
            if (e.Key == Key.Enter)
            {
                e.Handled = true;
                Add();
            }
        };
        panel.Children.Add(box);
        panel.Children.Add(Txt(T.Get("tags.note"), TextSize.Description, false, Muted)
            .With(t => t.VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center));
        return panel;
    }

    /// <summary>Saves and redraws, when the change changed something.</summary>
    public static void Change(Ctx x, Func<bool> change, Action changed)
    {
        if (change())
        {
            TagStore.Save(x.S.Tags);
            changed();
        }
    }

    private static Border Label(Control content) => new Border
    {
        BorderThickness = new Thickness(Space.Hair),
        CornerRadius = new CornerRadius(Radius.S),
        Padding = new Thickness(Space.S, Space.XXS),
        Child = content
    }.Themed(Border.BorderBrushProperty, BorderKey);
}
