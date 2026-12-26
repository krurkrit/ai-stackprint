// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;
using AiStackprint.Ui;

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;

using Xunit;

namespace AiStackprint.App.Tests;

/// <summary>Settings › Appearance › Fonts: what a row is for is printed under its name.</summary>
public class AppearanceFontsTests
{
    [AvaloniaFact]
    public void Each_font_role_shows_its_definition_under_its_name()
    {
        using var home = new FakeHome();
        var w = new Window { Width = 1180, Height = 1200 };
        w.Content = new ScrollViewer { Content = AppearanceSection.Build(new Ctx(new AppState(), w, _ => { }, () => { })) };
        w.Show();
        Ui.WaitUntil(() => Ui.Texts(w).Contains("Chart label"));
        var texts = Ui.Texts(w);
        Assert.All(FontRoles.All, role => Assert.Contains(role.Note.English, texts));
        foreach (var role in FontRoles.All)
        {
            var note = w.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Text == role.Note.English);
            Assert.True(note.Bounds.Width <= Widths.Label, $"{role.Label.English}: \"{role.Note.English}\" is {note.Bounds.Width:0} px wide, the label column {Widths.Label}");   // one line
            Assert.True(note.Bounds.Height < note.FontSize * 2, $"{role.Label.English}'s definition wraps");
        }

        Assert.DoesNotContain(w.GetVisualDescendants().OfType<Button>(), b => ToolTip.GetTip(b) is string tip && tip.StartsWith("About ", StringComparison.Ordinal) && FontRoles.All.Any(r => tip == $"About {r.Label.English.ToLowerInvariant()}"));   // no ⓘ on a font row
        w.Close();
    }
}
