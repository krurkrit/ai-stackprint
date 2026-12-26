// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>"Effort settings": every file that sets a model's effort level (<see cref="EffortSettings"/>), on a project's Files tab and the app's page. Read-only.</summary>
internal static class EffortSettingsCard
{
    /// <param name="app">One app's page; null: the apps in <paramref name="chosen"/>, with an App column.</param>
    /// <param name="project">Null: only what is not tied to a project.</param>
    /// <returns>Nothing visible until something is found: most apps and projects set no level.</returns>
    public static Control Build(Ctx x, string? app, IReadOnlySet<string> chosen, string? project)
    {
        var defs = x.S.Defs.Where(d => app == null ? chosen.Contains(d.Id) : d.Id == app).ToList();
        var items = x.S.Items.Where(i => i.Project == project || (i.Project == null && !Scanner.InProject(i.Level))).ToList();
        var host = new ContentControl { IsVisible = defs.Exists(d => d.Context is "claude" or "codex") };
        if (host.IsVisible)
        {
            Busy.Into(host, T.Get("effortSettings.reading"), _ => EffortSettings.Read(defs, items, project, PathUtil.Home), found =>
            {
                host.IsVisible = found.Count > 0;
                return Show(x, app == null, found);
            });
        }

        return host;
    }

    private static Border Show(Ctx x, bool apps, List<EffortSetting> found)
    {
        Col[] cols = [Cols.Level(), new(T.Get("keys.column.where"), "3*", Min: 160), Cols.Type(T.Get("effort.effort")), Cols.Action()];
        var rows = found.OrderBy(s => x.AppName(s.App), StringComparer.OrdinalIgnoreCase).ThenBy(s => s.Name != null).ThenBy(s => Array.IndexOf(Levels.Order, s.Level)).Select(s =>
        {
            var where = new StackPanel { Spacing = Space.XXS, Children = { s.Name == null ? Mono(KeysTable.Short(s.File)) : Txt(T.Get(s.Name), TextSize.TableCell, true), Txt(T.Get(s.Detail), TextSize.Description, false, Muted) } };
            List<Control> cells = [Level(s.Level), where, DotText(ItemNames.Effort(s.Value), EffortKey(s.Value)), IconBtn("open", T.Get("common.openFile"), () => PathUtil.OpenFile(s.File))];
            if (apps)
            {
                cells.Insert(0, Txt(x.AppName(s.App), TextSize.TableCell));
            }

            return new TableRow([.. cells]);
        });
        return Section("top_speed", T.Get("effortSettings.title"), new StackPanel
        {
            Spacing = Space.L,
            Children =
            {
                Table.Build(apps ? [Cols.App(), .. cols] : cols, rows),
                Txt(T.Get("effortSettings.note"), TextSize.Description, false, Muted)
            }
        });
    }
}
