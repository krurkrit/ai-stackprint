// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>"How Codex CLI reads": the app's rules for its instruction files (<see cref="ContextHow"/>) in a tinted panel at the right of its files.</summary>
internal partial class ContextSection
{
    private static Control WithHow(Control files, AppDefinitionRef app, ContextReport r)
    {
        var lines = ContextHow.For(r.AppId);
        if (lines.Count == 0)
        {
            return files;   // an app whose reading is not documented here: its files only
        }

        var how = new StackPanel { Spacing = Space.M };
        how.Children.Add(Txt(T.Get("context.how", ("app", app.Name)), TextSize.Badge, true));
        foreach (var (topic, text) in lines)
        {
            how.Children.Add(new StackPanel
            {
                Spacing = Space.XXS,
                Children =
                {
                    Txt(T.Get(topic), TextSize.Badge, true),
                    Txt(T.Get(text), TextSize.Description, false, Muted).With(t => t.TextWrapping = Avalonia.Media.TextWrapping.Wrap)
                }
            });
        }

        var panel = new Border
        {
            Width = Widths.SideList,
            CornerRadius = new CornerRadius(Radius.L),
            Padding = new Thickness(Space.L),
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top,
            Child = how
        }.Themed(Border.BackgroundProperty, MainKey);   // the page's tint: it reads as notes beside the card's own content
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = Space.XL, Children = { files, panel } };
        Grid.SetColumn(panel, 1);
        return grid;
    }
}
