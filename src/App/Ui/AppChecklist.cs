// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

using Avalonia.Controls;
using Avalonia.Controls.Primitives;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// Check boxes of AI apps, each with its logo and name, two a line: which apps a project uses (Add project folder, the project page, Settings › Projects).
/// The last one on stays on: a project with no app would list nothing.
/// </summary>
internal static class AppChecklist
{
    public static Control Build(IReadOnlyList<AppInfo> offered, HashSet<string> on, Action changed)
    {
        if (offered.Count == 0)
        {
            return Txt("No AI app is installed. Install one, then rescan.", TextSize.Description, false, Muted);
        }

        var grid = new UniformGrid { Columns = 2 };
        foreach (var a in offered)
        {
            var cb = new CheckBox
            {
                Content = AppName(a.Logo, a.Category, a.Name, Sizes.LogoS).With(n => n.Opacity = a.Installed ? 1 : Sizes.Dimmed),
                IsChecked = on.Contains(a.Id),
                Padding = new Avalonia.Thickness(Space.M, Math.Max(0, (Theme.InputHeight - Sizes.LogoS) / 2), 0, 0),   // the logo and name level with the box
                Margin = new Avalonia.Thickness(0, 0, Space.L, Space.XS)
            };
            if (!a.Installed)
            {
                ToolTip.SetTip(cb, "Not found on this computer");
            }

            cb.IsCheckedChanged += (_, _) =>
            {
                if (cb.IsChecked == true)
                {
                    on.Add(a.Id);
                }
                else if (on.Count <= 1 && on.Contains(a.Id))
                {
                    cb.IsChecked = true;   // the last one on stays on
                    return;
                }
                else
                {
                    on.Remove(a.Id);
                }

                changed();
            };
            grid.Children.Add(cb);
        }

        return grid;
    }
}
