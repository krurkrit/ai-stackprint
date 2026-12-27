// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

internal static partial class Dialogs
{
    /// <summary>Remove unused skills: a check box for each, nothing ticked at first. <paramref name="done"/> gets the ticked ones, or null on Cancel.</summary>
    internal static Window RemoveUnusedChoice(IReadOnlyList<Item> skills, Func<string, string> appName, Action<List<Item>?> done)
    {
        Window? w = null;
        var boxes = new List<(CheckBox Box, Item Skill)>();
        List<Item> Ticked() => [.. boxes.Where(b => b.Box.IsChecked == true).Select(b => b.Skill)];
        var ok = DangerBtn(T.Get("actions.remove"), () =>
        {
            done(Ticked());
            w!.Close(true);
        });
        void Changed()
        {
            var n = Ticked().Count;
            ok.IsEnabled = n > 0;
            ok.Content = n == 0 ? T.Get("actions.remove") : T.Get("uses.remove.count", ("count", n));
        }

        var list = new StackPanel();
        foreach (var i in skills)
        {
            var box = new CheckBox
            {
                Margin = new Thickness(0, Space.XS, Space.L, Space.XS),
                Content = new StackPanel
                {
                    Children =
                    {
                        Txt(i.Name, TextSize.Body, true),
                        Txt(string.Join(" · ", new[] { appName(i.App), i.Project != null ? Ctx.ProjectName(i.Project) : null, T.Get("uses.remove.tokens", ("tokens", SkillCheck.ListTokens(i).ToString("N0"))) }.OfType<string>()), TextSize.Description, false, Muted)
                    }
                }
            };
            Avalonia.Automation.AutomationProperties.SetName(box, i.Name);
            box.IsCheckedChanged += (_, _) => Changed();
            boxes.Add((box, i));
            list.Children.Add(box);
        }

        Changed();
        var body = new StackPanel
        {
            Spacing = Space.L,
            Children =
            {
                Txt(T.Get("uses.remove.text", ("count", skills.Count))),
                new ScrollViewer { MaxHeight = Heights.Viewer, Content = list },
                Txt(T.Get("uses.remove.backup"), TextSize.Description, false, Muted)
            }
        };
        w = Shell(T.Get("uses.remove.title"), body, Btn(T.Get("common.cancel"), () =>
        {
            done(null);
            w!.Close(false);
        }).With(b => b.IsCancel = true), ok);
        return w;
    }

    /// <summary>Shows <see cref="RemoveUnusedChoice"/>; the skills to remove, or null when cancelled.</summary>
    public static async Task<List<Item>?> RemoveUnused(Window owner, IReadOnlyList<Item> skills, Func<string, string> appName)
    {
        List<Item>? result = null;
        await RemoveUnusedChoice(skills, appName, r => result = r).ShowDialog<bool>(owner);
        return result;
    }
}
