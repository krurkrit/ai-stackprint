// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>Settings › Projects: the AI apps a new project starts with (<c>projectApps</c>); each project keeps its own, changed on its page.</summary>
internal static class ProjectAppsSection
{
    public static Control Build(Ctx x)
    {
        var st = x.S.Settings;
        var on = st.ProjectApps.ToHashSet(StringComparer.Ordinal);
        var offered = ProjectApps.Offered(x.S.Apps, on);
        var body = new StackPanel
        {
            Spacing = Space.L,
            Children =
            {
                Txt("Default apps for new projects. A project page shows only what its apps read. Existing projects keep their choice.", TextSize.Description, false, Muted),
                AppChecklist.Build(offered, on, () =>
                {
                    st.ProjectApps = [.. offered.Where(a => on.Contains(a.Id)).Select(a => a.Id)];
                    SettingsStore.Save(st);
                })
            }
        };
        return Section("folder", "AI apps for new projects", body);
    }
}
