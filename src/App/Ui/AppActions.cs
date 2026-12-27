// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia.Platform.Storage;

namespace AiStackprint.Ui;

/// <summary>User-confirmed changes from the app detail page. Every action asks first, then rescans.</summary>
internal static class AppActions
{
    /// <summary>Where a new skill can go: (label, level, project). User level first, then each project folder.</summary>
    private static List<(string Label, string Root)> Targets(Ctx x, AppDefinition d)
    {
        var t = new List<(string, string)>();
        if (SkillManager.TargetRoot(d, "User", null) is { } u)
        {
            t.Add((T.Get("actions.target.user", ("path", u)), u));
        }

        foreach (var p in Ctx.ByName(x.S.Projects))
        {
            if (SkillManager.TargetRoot(d, "Project", p) is { } r)
            {
                t.Add((T.Get("actions.target.project", ("project", Ctx.ProjectName(p)), ("path", r)), r));
            }
        }

        return t;
    }

    public static bool CanAddSkill(Ctx x, AppDefinition d) => Targets(x, d).Count > 0;

    /// <summary>Asks which app first (Skills page, project page), then adds as usual. A project limits targets to that project.</summary>
    public static void AddSkillPickApp(Ctx x, string? project) => Fire.Forget(AddSkillPickAppAsync(x, project));

    private static async Task AddSkillPickAppAsync(Ctx x, string? project)
    {
        var apps = x.S.Defs.Where(d => x.Info(d.Id) != null && (project == null ? CanAddSkill(x, d) : SkillManager.TargetRoot(d, "Project", project) != null))
            .OrderByDescending(d => x.Info(d.Id)!.Installed).ThenBy(d => d.Name).ToList();
        if (apps.Count == 0)
        {
            await Dialogs.Message(x.Owner, T.Get("library.addSkill"), T.Get("actions.addSkill.noApp"));
            return;
        }
        var ans = await Dialogs.Ask(x.Owner, T.Get("library.addSkill"), T.Get("actions.addSkill.which"), null, T.Get("actions.app"), [.. apps.Select(d => d.Name)], T.Get("actions.next"));
        if (ans is not { } a)
        {
            return;
        }

        AddSkill(x, apps[a.Choice], project);
    }

    public static void AddPluginPickApp(Ctx x) => Fire.Forget(AddPluginPickAppAsync(x));

    private static async Task AddPluginPickAppAsync(Ctx x)
    {
        var apps = x.S.Defs.Where(d => d.PluginCommands != null && x.Info(d.Id) != null).ToList();
        if (apps.Count == 1)
        {
            AddPlugin(x, apps[0]);
            return;
        }
        var ans = await Dialogs.Ask(x.Owner, T.Get("library.addPlugin"), T.Get("actions.addPlugin.which"), null, T.Get("actions.app"), [.. apps.Select(d => d.Name)], T.Get("actions.next"));
        if (ans is { } a)
        {
            AddPlugin(x, apps[a.Choice]);
        }
    }

    public static void AddSkill(Ctx x, AppDefinition d, string? project = null) => Fire.Forget(AddSkillAsync(x, d, project));

    private static async Task AddSkillAsync(Ctx x, AppDefinition d, string? project = null)
    {
        var picked = await x.Owner.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = T.Get("actions.addSkill.pick") });
        if (picked.Count == 0 || picked[0].TryGetLocalPath() is not { } src)
        {
            return;
        }

        var targets = Targets(x, d);
        if (project != null && SkillManager.TargetRoot(d, "Project", project) is { } pr)
        {
            targets = [(T.Get("actions.target.project", ("project", Ctx.ProjectName(project)), ("path", pr)), pr)];
        }

        var ans = await Dialogs.Ask(x.Owner, T.Get("actions.addSkill.title", ("app", d.Name)), T.Get("actions.addSkill.text", ("folder", Path.GetFileName(src.TrimEnd('/', '\\')))),
            null, T.Get("actions.addSkill.to"), [.. targets.Select(t => t.Label)], T.Get("library.addSkill"));
        if (ans is not { } a)
        {
            return;
        }

        await Try(x, T.Get("library.addSkill"), T.Get("actions.addSkill.failed"), () =>
        {
            var dest = SkillManager.Install(src, targets[a.Choice].Root, new ChangeNote(d.Name, Path.GetFileName(src.TrimEnd('/', '\\')), "Copied from " + src));
            return T.Get("actions.addSkill.done", ("path", dest));
        });
    }

    public static void RemoveSkill(Ctx x, Item skill) => Fire.Forget(RemoveSkillAsync(x, skill));

    private static async Task RemoveSkillAsync(Ctx x, Item skill)
    {
        if (SkillManager.CannotRemove(skill) is { } why)
        {
            await Dialogs.Message(x.Owner, T.Get("actions.removeSkill.cannot"), T.Get(why));
            return;
        }
        if (!await Dialogs.Confirm(x.Owner, T.Get("actions.remove.title", ("name", skill.Name)),
                T.Get("actions.removeSkill.text", ("source", skill.Source), ("path", DataFolder.Backups)), T.Get("actions.remove"), true))
        {
            return;
        }

        await Try(x, T.Get("library.removeSkill"), T.Get("actions.removeSkill.failed"),
            () => T.Get("actions.removeSkill.done", ("path", SkillManager.Remove(skill, new ChangeNote(x.AppName(skill.App), skill.Name, "Moved to the backups folder")))));
    }

    public static void RemoveUnused(Ctx x, List<Item> unused) => Fire.Forget(RemoveUnusedAsync(x, unused));

    private static async Task RemoveUnusedAsync(Ctx x, List<Item> unused)
    {
        if (await Dialogs.RemoveUnused(x.Owner, unused, x.AppName) is not { Count: > 0 } chosen)
        {
            return;
        }

        await Try(x, T.Get("uses.remove.title"), T.Get("actions.removeSkill.failed"), () =>
        {
            foreach (var skill in chosen)
            {
                SkillManager.Remove(skill, new ChangeNote(x.AppName(skill.App), skill.Name, "Moved to the backups folder"));
            }

            return T.Get("uses.remove.done", ("count", chosen.Count));
        });
    }

    public static void AddPlugin(Ctx x, AppDefinition d) => Fire.Forget(AddPluginAsync(x, d));

    private static async Task AddPluginAsync(Ctx x, AppDefinition d)
    {
        var scopes = new List<(string Label, string Scope, string? Project)> { (T.Get("actions.scope.user"), "user", null) };
        foreach (var p in Ctx.ByName(x.S.Projects))
        {
            scopes.Add((T.Get("actions.scope.project", ("project", Ctx.ProjectName(p))), "project", p));
        }

        var ans = await Dialogs.Ask(x.Owner, T.Get("actions.addPlugin.title", ("app", d.Name)), T.Get("actions.addPlugin.text", ("command", string.Join(' ', d.PluginCommands!.Install))),
            "name@marketplace", T.Get("actions.addPlugin.scope"), [.. scopes.Select(s => s.Label)], T.Get("actions.addPlugin.install"));
        if (ans is not { } a)
        {
            return;
        }

        var (_, scope, project) = scopes[a.Choice];
        await Run(x, T.Get("actions.installPlugin"), T.Get("actions.installPlugin.failed"), "actions.installPlugin.failedCode", () => PluginManager.Install(d, a.Text, scope, project),
            () => Note(ChangeKind.PluginInstall, d, a.Text, PluginManager.Build(d.PluginCommands.Install, a.Text, scope)));
    }

    public static void RemovePlugin(Ctx x, AppDefinition d, Item plugin) => Fire.Forget(RemovePluginAsync(x, d, plugin));

    private static async Task RemovePluginAsync(Ctx x, AppDefinition d, Item plugin)
    {
        List<string> cmd;
        try { cmd = PluginManager.Build(d.PluginCommands!.Remove, plugin.Name, plugin.Scope ?? "user"); }
        catch (SaidException e)
        {
            await Dialogs.Message(x.Owner, T.Get("actions.removePlugin.cannot"), T.Error(e));
            return;
        }
        var line = string.Join(' ', cmd);
        var text = plugin.Project is { } project ? T.Get("actions.removePlugin.textIn", ("project", project), ("command", line)) : T.Get("actions.removePlugin.text", ("command", line));
        if (!await Dialogs.Confirm(x.Owner, T.Get("actions.remove.title", ("name", plugin.Name)), text, T.Get("actions.remove"), true))
        {
            return;
        }

        await Run(x, T.Get("library.removePlugin"), T.Get("actions.removePlugin.failed"), "actions.removePlugin.failedCode", () => PluginManager.Remove(d, plugin), () => Note(ChangeKind.PluginRemove, d, plugin.Name, cmd));
    }

    public static void RemoveApp(Ctx x, AppDefinition d) => Fire.Forget(RemoveAppAsync(x, d));

    private static async Task RemoveAppAsync(Ctx x, AppDefinition d)
    {
        var builtIn = d.Origin == AppOrigin.Custom && x.S.Def(d.Id) != d;   // your entry for a tool that is now built in
        if (!await Dialogs.Confirm(x.Owner, T.Get("actions.remove.title", ("name", d.Name)),
                builtIn ? T.Get("actions.removeApp.builtIn", ("app", d.Name)) : T.Get("actions.removeApp.text"),
                T.Get("actions.remove"), true))
        {
            return;
        }

        await Try(x, T.Get("actions.removeApp"), T.Get("actions.removeApp.failed"), () =>
        {
            AppCatalog.RemoveUser(d.Id);
            x.S.Use(AppCatalog.Read());
            return "";
        }, back: !builtIn);
    }

    public static void Hide(Ctx x, AppDefinition d)
    {
        if (!x.S.Settings.HiddenApps.Contains(d.Id))
        {
            x.S.Settings.HiddenApps.Add(d.Id);
        }

        SettingsStore.Save(x.S.Settings);
        x.Go("Apps");
        x.Rescan();
    }

    private static async Task Try(Ctx x, string title, string failed, Func<string> act, bool back = false)
    {
        try
        {
            var msg = act();
            if (msg != "")
            {
                await Dialogs.Message(x.Owner, title, msg);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            await Dialogs.Message(x.Owner, failed, T.Error(e));
        }
        if (back)
        {
            x.Go("Apps");
        }

        x.Rescan();
    }

    /// <summary>Records a change made by an app's own command, for the History page (no backup: nothing to restore).</summary>
    internal static void Note(string kind, AppDefinition d, string item, IReadOnlyList<string> command) =>
        ChangeBackups.Note(DataFolder.Backups, kind, new ChangeNote(d.Name, item, string.Join(' ', command)), DateTime.Now, command: command);

    /// <summary>Runs an app's own command and shows what it said; <paramref name="done"/> runs when it succeeded.</summary>
    /// <param name="failedCode">The id of the title when the command ended with a code other than 0.</param>
    private static async Task Run(Ctx x, string title, string failed, string failedCode, Func<Task<(int Code, Phrase Output)>> act, Action done)
    {
        try
        {
            var (code, output) = await act();
            if (code == 0)
            {
                done();
            }

            await Dialogs.Message(x.Owner, code == 0 ? title : T.Get(failedCode, ("code", code)), T.Get(output), mono: true);
        }
        catch (Exception e) when (e is IOException or System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            await Dialogs.Message(x.Owner, failed, T.Error(e));
        }
        x.Rescan();
    }
}
