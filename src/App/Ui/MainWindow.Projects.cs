// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia.Controls;
using Avalonia.Platform.Storage;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>Project folders: kept in projects.json; a folder that no longer exists is greyed in the menu, to relocate (click) or remove (bin).</summary>
internal partial class MainWindow
{
    private void LoadProjects() => LoadProjects(_s);

    internal static void LoadProjects(AppState s)
    {
        foreach (var p in ProjectStore.Load())
        {
            s.Projects.Add(p.Path);
            s.ProjectAdded[p.Path] = p.Added;
            if (p.Apps != null)
            {
                s.ProjectApps[p.Path] = [.. p.Apps];
            }
        }
    }

    private void SaveProjects() =>
        ProjectStore.Save(_s.Projects.Select(p => new SavedProject(p, _s.ProjectAdded.GetValueOrDefault(p, DateTime.UtcNow), _s.ProjectApps.GetValueOrDefault(p))));

    private async Task<string?> PickFolder(string title)
    {
        var r = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = title });
        return r.Count == 0 ? null : r[0].TryGetLocalPath();
    }

    private void AddProject() => Fire.Forget(AddProjectAsync());

    private async Task AddProjectAsync()
    {
        if (await PickFolder("Project folder") is not { } p)
        {
            return;
        }

        if (_s.Projects.Find(o => ProjectStore.Same(o, p)) is { } known)
        {
            await Dialogs.Message(this, "Project already added", $"{Ctx.ProjectName(known)} is already in the list ({known}). It opens instead; a folder is listed once.", warn: true);
            Go("Project:" + known);
            return;
        }

        // Which AI apps work there: its page lists only what they read (the projectApps setting is ticked at first)
        if (await Dialogs.ProjectApps(this, p, true, ProjectApps.Offered(_s.Apps, _s.Settings.ProjectApps.ToHashSet()), _s.Settings.ProjectApps.ToHashSet()) is not { } apps)
        {
            return;
        }

        _s.Projects.Add(p);
        _s.ProjectAdded[p] = DateTime.UtcNow;
        _s.ProjectApps[p] = apps;
        SaveProjects();
        _view = "Project:" + p;
        Scan();
    }

    private void FindProjects() => Fire.Forget(FindProjectsAsync());

    /// <summary>Adds the folders ticked in Find projects, each with the apps that ran in it, then scans once.</summary>
    private async Task FindProjectsAsync()
    {
        var defs = _x.ShownDefs;
        var projects = _s.Projects.ToList();
        if (await Dialogs.FindProjects(this, ct => ProjectFinder.Find(defs, projects, ct), _x.AppName) is not { Count: > 0 } found)
        {
            return;
        }

        foreach (var f in found.Where(f => !_s.Projects.Exists(p => ProjectStore.Same(p, f.Path))))
        {
            _s.Projects.Add(f.Path);
            _s.ProjectAdded[f.Path] = DateTime.UtcNow;
            _s.ProjectApps[f.Path] = [.. f.Apps.Select(LimitAccounts.AppOf).Distinct()];   // a project uses an app, whichever account
        }

        SaveProjects();
        _view = "Projects";
        Scan();
    }

    /// <summary>Asks first; only the entry in the list goes, never the folder.</summary>
    private void RemoveProject(string p) => Fire.Forget(RemoveProjectAsync(p));

    private async Task RemoveProjectAsync(string p)
    {
        if (!await Dialogs.Confirm(this, "Remove project", $"Remove {Ctx.ProjectName(p)} from the list?\n{p}\n\nThe folder and its files are not touched; add it again at any time.", "Remove", danger: true))
        {
            return;
        }

        if (_projectRows.TryGetValue(p, out var shown))
        {
            await Motion.Remove(shown);   // the menu item closes up before the menu is built again
        }

        _projectRows.Remove(p);

        _s.Projects.Remove(p);
        _s.ProjectAdded.Remove(p);
        _s.ProjectApps.Remove(p);
        SaveProjects();
        _view = "Dashboard";
        Scan();
    }

    /// <summary>The folder was moved: the chosen folder takes the old one's place in the list and keeps its added date.</summary>
    private void RelocateProject(string old) => Fire.Forget(RelocateProjectAsync(old));

    private async Task RelocateProjectAsync(string old)
    {
        if (await PickFolder($"New location of {Ctx.ProjectName(old)}") is not { } p)
        {
            return;
        }

        var i = _s.Projects.IndexOf(old);
        if (i < 0)
        {
            return;
        }

        if (_s.Projects.Find(o => o != old && ProjectStore.Same(o, p)) is { } known)
        {
            await Dialogs.Message(this, "Project already added", $"{Ctx.ProjectName(known)} is already in the list ({known}). Choose another folder, or remove {Ctx.ProjectName(old)} from the list.", warn: true);
            return;
        }

        _s.Projects[i] = p;
        _s.ProjectAdded[p] = _s.ProjectAdded.GetValueOrDefault(old, DateTime.UtcNow);
        if (_s.ProjectApps.Remove(old, out var apps))
        {
            _s.ProjectApps[p] = apps;   // the moved folder keeps its apps
        }

        if (p != old)
        {
            _s.ProjectAdded.Remove(old);
        }

        SaveProjects();
        _view = "Project:" + p;
        Scan();
    }

    /// <summary>Change on a project page: which AI apps work there; the page shows the new choice at once (nothing is scanned again).</summary>
    private void ChooseProjectApps(string p) => Fire.Forget(ChooseProjectAppsAsync(p));

    private async Task ChooseProjectAppsAsync(string p)
    {
        var now = ProjectApps.For(_s, p);
        if (await Dialogs.ProjectApps(this, p, false, ProjectApps.Offered(_s.Apps, now), now) is not { } apps)
        {
            return;
        }

        _s.ProjectApps[p] = apps;
        SaveProjects();
        Refresh();
    }

    /// <summary>The title over the projects in the menu: opens the Projects page. In the collapsed menu, a line and an entry with an icon.</summary>
    private Control ProjectsTitle()
    {
        if (!_navOpen)
        {
            return new StackPanel { Children = { Section("PROJECTS"), Go("folder_open", "Projects", "Projects") } };
        }

        var key = _view == "Projects" ? Accent : Muted;
        var title = new Button
        {
            Content = Row(Txt("PROJECTS", TextSize.MenuSection, false, key), Icon("chevron_right", IconSize.XS).Themed(ForegroundProperty, key)),
            Background = Avalonia.Media.Brushes.Transparent,
            BorderThickness = new Avalonia.Thickness(0),
            Padding = new Avalonia.Thickness(Space.L, Space.XS),
            Margin = new Avalonia.Thickness(0, Space.L, 0, 0),
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch,
            HorizontalContentAlignment = Avalonia.Layout.HorizontalAlignment.Left
        };
        ToolTip.SetTip(title, "Every project side by side: use, cost and health");
        Avalonia.Automation.AutomationProperties.SetName(title, "Projects");
        title.Click += (_, _) => Go("Projects");
        return title;
    }

    private readonly Dictionary<string, Control> _projectRows = [];

    /// <summary>A project in the menu (kept by folder, so removing it can close it up); a missing folder is greyed, a click picks its new location and a bin removes it from the list.</summary>
    private Control ProjectRow(string p)
    {
        var made = MakeProjectRow(p);
        _projectRows[p] = made;
        return made;
    }

    private Control MakeProjectRow(string p)
    {
        if (Directory.Exists(p))
        {
            return Go("folder", Ctx.ProjectName(p), "Project:" + p).With(b =>
            {
                ToolTip.SetTip(b, p);
                b.ContextRequested += (_, e) =>
                {
                    TagUi.Menu(_x, Tags.ProjectKey(p), () =>
                    {
                        if (ItemBrowser.Split(_view).Page == "Project:" + p)
                        {
                            Go(_view);   // its page shows the tags
                        }
                    }).Open(b);
                    e.Handled = true;
                };
            });
        }

        var row = NavBtn("folder", Ctx.ProjectName(p), () => RelocateProject(p)).Themed(Button.ForegroundProperty, Muted);
        ToolTip.SetTip(row, $"Folder not found: {p}\nClick to choose where it moved.");
        if (!_navOpen)
        {
            return row;
        }

        var bin = IconBtn("delete", "Remove from the list", () => RemoveProject(p));
        var dock = new DockPanel();
        DockPanel.SetDock(bin, Dock.Right);
        dock.Children.Add(bin);
        dock.Children.Add(row);
        return dock;
    }
}
