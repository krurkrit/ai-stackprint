// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

internal static partial class Dialogs
{
    /// <summary>Find projects: the folders AI apps ran in that are not in the list (<see cref="ProjectFinder"/>), nothing ticked at first. <paramref name="done"/> gets the ticked ones, or null on Cancel.</summary>
    internal static Window FindProjectsChoice(Func<CancellationToken, List<FoundProject>> find, Func<string, string> appName, Action<List<FoundProject>?> done)
    {
        Window? w = null;
        var on = new HashSet<string>(StringComparer.Ordinal);
        var all = new List<FoundProject>();
        var ok = Btn("Add projects", () =>
        {
            done([.. all.Where(f => on.Contains(f.Path))]);
            w!.Close(true);
        }, true).With(b => b.IsDefault = true);
        void Changed()
        {
            ok.IsEnabled = on.Count > 0;
            ok.Content = on.Count switch { 0 => "Add projects", 1 => "Add 1 project", _ => $"Add {on.Count:N0} projects" };
        }

        Changed();
        var list = new ContentControl();
        Busy.Into(list, "Looking through the session logs…", find, found =>
        {
            all = found;
            return FoundList(found, appName, on, Changed);
        });
        var body = new StackPanel
        {
            Spacing = Space.L,
            Children = { Txt("Folders where your AI apps ran and that are not in your list, the last used first. Adding one only puts it in the list; nothing in the folder changes.", TextSize.Description, false, Muted), list }
        };
        w = Shell("Find projects", body, Btn("Cancel", () =>
        {
            done(null);
            w!.Close(false);
        }).With(b => b.IsCancel = true), ok);
        return w;
    }

    /// <summary>Shows <see cref="FindProjectsChoice"/>; the folders to add, or null when cancelled.</summary>
    public static async Task<List<FoundProject>?> FindProjects(Window owner, Func<CancellationToken, List<FoundProject>> find, Func<string, string> appName)
    {
        List<FoundProject>? result = null;
        await FindProjectsChoice(find, appName, r => result = r).ShowDialog<bool>(owner);
        return result;
    }

    private static Control FoundList(List<FoundProject> found, Func<string, string> appName, HashSet<string> on, Action changed)
    {
        if (found.Count == 0)
        {
            return Txt("Nothing new: every folder the session logs name is in your list, or no longer exists.");
        }

        var minor = found.Count(f => f.Minor);
        var rows = new StackPanel();
        void Fill(bool withMinor)
        {
            rows.Children.Clear();
            foreach (var f in found.Where(f => withMinor || !f.Minor))
            {
                rows.Children.Add(FoundRow(f, appName, on, changed));
            }

            if (rows.Children.Count == 0)
            {
                rows.Children.Add(Txt("Only folders with one session, or inside another project.", TextSize.Description, false, Muted));
            }
        }

        Fill(false);
        var body = new StackPanel { Spacing = Space.L, Children = { new ScrollViewer { MaxHeight = Heights.Viewer, Content = rows } } };
        if (minor > 0)
        {
            var more = new CheckBox { Content = Txt($"Show folders with one session and folders inside another project ({minor:N0})", TextSize.Description) };
            more.IsCheckedChanged += (_, _) =>
            {
                if (more.IsChecked != true)
                {
                    on.ExceptWith(found.Where(f => f.Minor).Select(f => f.Path));   // never add one that is not on screen
                    changed();
                }

                Fill(more.IsChecked == true);
            };
            body.Children.Add(more);
        }

        return body;
    }

    private static CheckBox FoundRow(FoundProject f, Func<string, string> appName, HashSet<string> on, Action changed)
    {
        var text = new StackPanel
        {
            Spacing = Space.XXS,
            Children = { Row(Txt(Ctx.ProjectName(f.Path), TextSize.Body, true), Txt(string.Join(", ", f.Apps.Select(appName)), TextSize.Description, false, Muted)), Mono(KeysTable.Short(f.Path)) }
        };
        var use = new StackPanel
        {
            Spacing = Space.XXS,
            Children =
            {
                Txt(f.Sessions == 1 ? "1 session" : $"{f.Sessions:N0} sessions", TextSize.Description).With(t => t.HorizontalAlignment = HorizontalAlignment.Right),
                Txt(TimeText.Of(f.Last), TextSize.Description, false, Muted).With(t => t.HorizontalAlignment = HorizontalAlignment.Right)
            }
        };
        var row = new Grid { ColumnDefinitions = [new(GridLength.Star), new(GridLength.Auto)], ColumnSpacing = Space.L, Children = { text, use } };
        Grid.SetColumn(use, 1);
        var box = new CheckBox { Content = row, IsChecked = on.Contains(f.Path), HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch, Margin = new Thickness(0, Space.XS, Space.L, Space.XS) };
        Avalonia.Automation.AutomationProperties.SetName(box, f.Path);
        box.IsCheckedChanged += (_, _) =>
        {
            if (box.IsChecked == true)
            {
                on.Add(f.Path);
            }
            else
            {
                on.Remove(f.Path);
            }

            changed();
        };
        return box;
    }
}
