// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;
using AiStackprint.Ui;

using Avalonia;
using Avalonia.Headless.XUnit;
using Avalonia.Media;

using Xunit;

namespace AiStackprint.App.Tests;

/// <summary>The type scale below Body comes from the font roles: the defaults are Fluent's, and each role reaches the text it is for.</summary>
public class TypeScaleTests
{
    private static void Apply(Action<Models.Settings>? change = null)
    {
        var s = SettingsStore.Defaults();
        change?.Invoke(s);
        Theme.Appearance(Application.Current!, s);
    }

    [AvaloniaFact]
    public void With_the_default_settings_the_steps_and_the_size_of_a_title_are_what_they_always_were()
    {
        Apply();
        using var _ = new Reset();
        Assert.Equal([10, 12, 16, 20, 24, 24], new double[] { TextSize.ChartLabel, TextSize.Description, TextSize.Subtitle, TextSize.Title, TextSize.Page, TextSize.Display });
        Assert.Equal(16, W.Title("Skills").FontSize);                    // a card title: 16, not scaled again by Headings
        Assert.Equal(14, W.Sel("Skills", TextSize.Body, true).FontSize);  // bold text at Body size stays Body size
        Assert.Equal(24, W.PageTitle("Apps").FontSize);
    }

    [AvaloniaFact]
    public void A_role_set_in_Appearance_reaches_its_text_and_Body_scales_all_of_them()
    {
        using var _ = new Reset();
        Apply(s => s.Fonts[FontRoles.PageTitle].Size = new() { Mode = Models.FontMode.Set, Value = 30 });
        Assert.Equal(30, W.PageTitle("Apps").FontSize);
        Assert.Equal(24, W.Figure("1.2M").FontSize);   // Numbers did not change
        Apply(s => s.Fonts[FontRoles.Body].Size.Value = 18);
        Assert.Equal(20, W.Title("Skills").FontSize);
        Assert.Equal(28, W.PageTitle("Apps").FontSize);
        Assert.Equal(16, W.Size(TextSize.Description));
        Assert.Equal(14, W.Size(TextSize.ChartLabel));
    }

    [AvaloniaFact]
    public void Page_title_and_Numbers_take_their_own_weight_and_Headings_none_of_theirs()
    {
        using var _ = new Reset();
        Apply(s =>
        {
            s.Fonts[FontRoles.PageTitle].Weight = new() { Mode = Models.FontMode.Set, Value = 300 };
            s.Fonts[FontRoles.Figure].Weight = new() { Mode = Models.FontMode.Set, Value = 500 };
        });
        Assert.Equal(FontWeight.Light, W.PageTitle("Apps").FontWeight);
        Assert.Equal(FontWeight.Medium, W.Figure("1.2M").FontWeight);
        Assert.Equal(FontWeight.Bold, W.Title("Skills").FontWeight);
    }

    [AvaloniaFact]
    public void Description_and_Chart_label_weight_and_family_reach_the_text_of_their_size_and_nothing_else()
    {
        using var _ = new Reset();
        Apply(s =>
        {
            s.Fonts[FontRoles.Description].Weight = new() { Mode = Models.FontMode.Set, Value = 600 };
            s.Fonts[FontRoles.ChartLabel].Family = new() { Mode = Models.FontMode.Set, Value = "Roboto" };
        });
        Assert.Equal(FontWeight.SemiBold, W.Txt("hint", TextSize.Description).FontWeight);
        Assert.Equal(FontWeight.SemiBold, W.Sel("hint", TextSize.Description).FontWeight);
        Assert.Equal(FontWeight.SemiBold, W.WithDot(new Avalonia.Controls.Border(), "ok", TextSize.Description).FontWeight);
        Assert.Equal(FontWeight.Normal, W.Txt("body").FontWeight);                          // Body text is not a note
        Assert.Equal(FontWeight.Normal, W.Txt("tick", TextSize.ChartLabel).FontWeight);            // Chart label kept its weight
        Assert.Contains("Roboto", W.Txt("tick", TextSize.ChartLabel).FontFamily.Name);
        Assert.DoesNotContain("Roboto", W.Txt("hint", TextSize.Description).FontFamily.Name);
        Assert.Equal(W.Emphasis, W.Txt("name", TextSize.Description, true).FontWeight);            // bold still means Emphasis
        Assert.Equal(Theme.Mono, W.Mono("path", TextSize.Path).FontFamily);                  // code keeps the Code & logs font
        Assert.Equal(FontWeight.SemiBold, W.Face(TextSize.Description).Weight);                    // chart labels drawn by hand
        var button = new Avalonia.Controls.Button().Styled(TextSize.Description);
        Assert.Equal((FontWeight.SemiBold, W.Size(TextSize.Description)), (button.FontWeight, button.FontSize));
    }

    [AvaloniaFact]
    public void Table_header_and_Badge_keep_their_own_weight_when_bold_and_Path_keeps_the_code_family()
    {
        using var _ = new Reset();
        Apply(s => s.Fonts[FontRoles.Badge].Weight = new() { Mode = Models.FontMode.Set, Value = 300 });
        Assert.Equal(FontWeight.Light, W.Txt("new", TextSize.Badge, true).FontWeight);        // bold does not replace the Badge weight
        Assert.Equal(FontWeight.SemiBold, W.Txt("Name", TextSize.TableHeader, true).FontWeight);
        Assert.Equal(Theme.Mono, W.Mono("~/.claude").FontFamily);
        Assert.Equal(W.Size(TextSize.Path), W.Mono("~/.claude").FontSize);
    }

    private sealed class Reset : IDisposable
    {
        public void Dispose() => Theme.Appearance(Application.Current!, SettingsStore.Defaults());
    }
}
