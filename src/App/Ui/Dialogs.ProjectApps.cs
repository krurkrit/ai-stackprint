// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

internal static partial class Dialogs
{
    /// <summary>
    /// Which AI apps work in a project (adding it, or Change on its page). <paramref name="done"/> gets the chosen app ids, or null on Cancel.
    /// </summary>
    internal static Window ProjectAppsChoice(string project, bool adding, IReadOnlyList<AppInfo> offered, IReadOnlySet<string> chosen, Action<List<string>?> done)
    {
        Window? w = null;
        var on = chosen.Where(c => offered.Any(a => a.Id == c)).ToHashSet(StringComparer.Ordinal);
        if (on.Count == 0 && offered.Count > 0)
        {
            on.Add(offered[0].Id);   // none of the defaults is here: the first app, so the project lists something
        }

        var ok = Btn(adding ? "Add project" : "Save", () =>
        {
            done([.. offered.Where(a => on.Contains(a.Id)).Select(a => a.Id)]);
            w!.Close(true);
        }, true).With(b =>
        {
            b.IsDefault = true;
            b.IsEnabled = on.Count > 0;
        });
        var body = new StackPanel
        {
            Spacing = Space.L,
            Children =
            {
                Txt("Which AI apps work in this project? Its page lists only what they read: instruction files, skills, commands, servers and checks. " +
                    (adding ? "Change it any time from the project page; the starting choice is in Settings › Projects." : "Nothing in the folder changes."), TextSize.Description, false, Muted),
                new ScrollViewer { MaxHeight = Heights.Viewer, Content = AppChecklist.Build(offered, on, () => { }) }
            }
        };
        w = Shell($"AI apps for {Ctx.ProjectName(project)}", body, Btn("Cancel", () =>
        {
            done(null);
            w!.Close(false);
        }).With(b => b.IsCancel = true), ok);
        return w;
    }

    /// <summary>Shows <see cref="ProjectAppsChoice"/>; the chosen app ids, or null when cancelled.</summary>
    public static async Task<List<string>?> ProjectApps(Window owner, string project, bool adding, IReadOnlyList<AppInfo> offered, IReadOnlySet<string> chosen)
    {
        List<string>? result = null;
        await ProjectAppsChoice(project, adding, offered, chosen, r => result = r).ShowDialog<bool>(owner);
        return result;
    }
}
