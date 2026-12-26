// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>The ⓘ button after the search box of the skill, plugin and command pages: click opens how the search works (<see cref="Services.SearchQuery"/>, <see cref="Services.ItemSearch"/>).</summary>
internal static class SearchHelp
{
    private static (string Field, string What)[] Fields =>
    [
        ("name:", T.Get("help.search.name")), ("desc:", T.Get("help.search.desc")), ("author:", T.Get("help.search.author")), (T.Get("help.search.keyword.fields"), T.Get("help.search.keyword")), ("path:", T.Get("help.search.path")),
        ("has:", T.Get("help.search.has"))
    ];

    private static (string Example, string Means)[] Examples =>
    [
        ("git review", T.Get("help.search.words")),
        ("\"code review\"", T.Get("help.search.phrase")),
        ("author:lauren", T.Get("help.search.contains")),
        ("author:\"Lauren\"", T.Get("help.search.exact")),
        ("has:mcp keyword:git", T.Get("help.search.two"))
    ];

    public static Button Button()
    {
        var list = new InfoPanel(T.Get("help.search.title"))
        {
            Spacing = Space.L,
            Width = Widths.DialogS
        };
        list.Children.Add(Txt(T.Get("help.search.intro"), TextSize.Description));
        list.Children.Add(Rows(T.Get("help.search.oneField"), Fields.Select(f => (f.Field, f.What))));
        list.Children.Add(Rows(T.Get("help.search.examples"), Examples.Select(e => (e.Example, e.Means))));
        list.Children.Add(Txt(T.Get("help.search.quotes"), TextSize.Description, false, Text));
        var b = IconBtn("info", T.Get("help.search.tip"), () => { });
        b.Flyout = InfoFlyout.Make(list, PlacementMode.BottomEdgeAlignedRight);
        return b;
    }

    private static StackPanel Rows(string title, IEnumerable<(string Code, string Text)> rows)
    {
        var sp = new StackPanel { Spacing = Space.XS };
        sp.Children.Add(Title(title, TextSize.Body));
        foreach (var (code, text) in rows)
        {
            sp.Children.Add(new StackPanel
            {
                Spacing = Space.XXS,
                Children = { Mono(code), Txt(text, TextSize.Description, false, Text) }
            });
        }

        return sp;
    }
}
