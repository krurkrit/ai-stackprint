// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;
using AiStackprint.Ui;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;
using Xunit;

namespace AiStackprint.App.Tests;

/// <summary>Settings › Appearance › Fonts: what a row is for is behind its ⓘ, not on the page.</summary>
public class AppearanceFontsTests
{
    [AvaloniaFact]
    public void Each_font_role_has_an_info_button_with_its_definition_and_the_page_does_not_print_it()
    {
        using var home = new FakeHome();
        var w = new Window { Width = 1180, Height = 1200 };
        w.Content = new ScrollViewer { Content = AppearanceSection.Build(new Ctx(new AppState(), w, _ => { }, () => { })) };
        w.Show();
        Ui.WaitUntil(() => Ui.Texts(w).Contains("Fine print"));
        var texts = Ui.Texts(w);
        foreach (var role in FontRoles.All)
        {
            Assert.DoesNotContain(role.Note, texts);   // not printed under the name
            var info = w.GetVisualDescendants().OfType<Button>().Single(b => ToolTip.GetTip(b) as string == $"About {role.Label.ToLowerInvariant()}");
            var flyout = Assert.IsType<Flyout>(info.Flyout);
            var shown = ((Control)flyout.Content!).GetLogicalDescendants().Prepend((ILogical)flyout.Content!).OfType<TextBlock>().Select(t => t.Text).Where(t => !string.IsNullOrEmpty(t));
            Assert.Equal(role.Note, Assert.Single(shown));   // a click shows the definition
        }

        w.Close();
    }
}
