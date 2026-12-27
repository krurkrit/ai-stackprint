// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// The Version column and Update button of the Plugins and Skills pages: what the daily check (<see cref="UpdateChecker"/>) found. A skill from a plugin follows
/// its plugin; a skill whose folder is a git clone (<see cref="GitSkillUpdates"/>) or that a skills tool installed (<see cref="ToolSkillUpdates"/>) has its own result, and the Skills page's Source column says which.
/// </summary>
internal partial class ItemBrowser
{
    internal const string NotChecked = "Not checked";   // a value of the Updates filter; shown with ItemNames.Update
    private readonly Dictionary<string, GitRepo?> _repos = [];   // per skill folder, read once per scan

    /// <summary>The plugin a skill ships in, as a row of the scan.</summary>
    private Item? PluginOf(Item skill) => skill.Plugin == null ? null : _x.S.Items.FirstOrDefault(p => p.Kind == "Plugin" && p.App == skill.App && p.Name == skill.Plugin);

    /// <summary>The clone a skill's folder is, or null.</summary>
    private GitRepo? RepoOf(Item skill)
    {
        if (skill.Plugin != null || !Path.GetFileName(skill.Path).Equals("SKILL.md", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var folder = Path.GetDirectoryName(skill.Path)!;
        if (!_repos.TryGetValue(folder, out var repo))
        {
            _repos[folder] = repo = GitRepo.Read(folder);
        }

        return repo;
    }

    private SkillsLock? _lock;   // the skills tool's lock file, read once per scan
    private readonly Dictionary<string, ToolSkill?> _tools = [];   // per skill folder, as finding one can follow a link

    /// <summary>What a skills tool recorded about a skill, or null. A clone goes by its git files.</summary>
    private ToolSkill? ToolOf(Item skill)
    {
        if (skill.Kind != "Skill" || skill.Plugin != null || !Path.GetFileName(skill.Path).Equals("SKILL.md", StringComparison.OrdinalIgnoreCase) || RepoOf(skill) != null)
        {
            return null;
        }

        var folder = Path.GetDirectoryName(skill.Path)!;
        if (!_tools.TryGetValue(folder, out var tool))
        {
            _tools[folder] = tool = (_lock ??= SkillsLock.Read()).Find(folder);
        }

        return tool;
    }

    /// <summary>What the check found for a plugin, or for a skill (its plugin's result when it ships in one); null while the check is off or has not seen it.</summary>
    private UpdateItem? UpdateOf(Item i)
    {
        if (!_x.S.Settings.CheckItemUpdates)
        {
            return null;
        }

        if (i.Kind == "Plugin")
        {
            return _x.S.Updates.Find("Plugin", i.App, MarketplaceUpdates.KeyOf(i.Name, i.Scope, i.Project));
        }

        if (i.Kind == "Skill" && PluginOf(i) is { } p)
        {
            return _x.S.Updates.Find("Plugin", p.App, MarketplaceUpdates.KeyOf(p.Name, p.Scope, p.Project));
        }

        return i.Kind == "Skill" && (RepoOf(i)?.Folder ?? ToolOf(i)?.Folder) is { } folder ? _x.S.Updates.Find("Skill", i.App, folder) : null;
    }

    /// <summary>Shows only the rows with a newer version (the Dashboard's Updates card); the search and the other filters are cleared.</summary>
    public void OnlyUpdates()
    {
        Reset();
        UseTabs.ToList(_x, _kind);   // the Update buttons are on the List tab
        _filter.Bar.Only("filter.updates", UpdateStatus.Available);
    }

    /// <summary>The filter value: its status, or Not checked.</summary>
    private string UpdateStatusOf(Item i) => UpdateOf(i)?.Status ?? NotChecked;

    /// <summary>Where a skill came from: its plugin, its git clone, a skills tool, or nothing recorded.</summary>
    private Control SourceCell(Item i)
    {
        if (i.Plugin != null)
        {
            return Txt(T.Get("library.source.plugin", ("plugin", i.Plugin)) + (PluginOf(i)?.Version is { Length: > 0 } v ? " " + v : ""), TextSize.Description).With(t => t.TextWrapping = Avalonia.Media.TextWrapping.Wrap);
        }

        return (RepoOf(i) is { } repo ? GitSkillUpdates.SourceOf(repo) : ToolOf(i)?.Shown) is { } source
            ? SourceLines(T.Get(source), UpdateOf(i))
            : Txt(T.Get("library.source.none"), TextSize.Description, false, Muted);
    }

    /// <summary>The source, and below it why there is no update to press: your own changes, or a source that is not asked.</summary>
    private static StackPanel SourceLines(string source, UpdateItem? u)
    {
        var lines = new StackPanel { Children = { Txt(source, TextSize.Description).With(t => t.TextWrapping = Avalonia.Media.TextWrapping.Wrap) } };
        if (u is { Available: true, Changes: > 0 })
        {
            lines.Children.Add(Txt(T.Get("library.source.changed"), TextSize.Description, false, WarningKey).With(t => t.TextWrapping = Avalonia.Media.TextWrapping.Wrap));
        }
        else if (u is { Status: UpdateStatus.Unknown })
        {
            lines.Children.Add(Txt(T.Get("update.cannotCheck.why", ("why", T.Said(u.Why))), TextSize.Description, false, Muted).With(t => t.TextWrapping = Avalonia.Media.TextWrapping.Wrap));
        }

        return lines;
    }

    /// <summary>The installed version; when a newer one is listed, "2.5.0 → 2.5.1" in the success color; one that cannot be checked says why in a tip.</summary>
    private Control VersionCell(Item i)
    {
        var u = UpdateOf(i);
        var git = u?.Kind == "Skill";
        string Short(string? v) => git ? GitRepo.Short(v) : v ?? "–";
        if (u is { Available: true })
        {
            return Txt($"{Short(u.Installed)} → {Short(u.Latest)}", TextSize.Description, false, SuccessKey).With(t => t.TextWrapping = Avalonia.Media.TextWrapping.Wrap);
        }

        var shown = i.Kind == "Plugin" ? i.Version : u?.Installed ?? (i.Kind == "Skill" ? PluginOf(i)?.Version ?? RepoOf(i)?.Commit ?? ToolOf(i)?.Hash : null);
        return (shown is { Length: > 0 } s ? Txt(git || RepoOf(i) != null || ToolOf(i) != null ? GitRepo.Short(s) : s, TextSize.Description) : Txt("–", TextSize.Description, false, Muted)).With(t =>   // "–" like every empty value
        {
            if (u is { Status: UpdateStatus.Unknown })
            {
                ToolTip.SetTip(t, T.Get("update.cannotCheck.why", ("why", T.Said(u.Why))));
            }
        });
    }

    /// <summary>
    /// An Update button when a newer version is listed: a plugin's (also on the rows of the skills it ships), or a cloned skill's, which is off while the folder
    /// has your own changes.
    /// </summary>
    private Button? UpdateButton(Item i)
    {
        if (UpdateOf(i) is not { Available: true } u)
        {
            return null;
        }

        if (u.Kind == "Skill")
        {
            return UpdateView.SkillButton(_x, i, u);
        }

        var plugin = i.Kind == "Plugin" ? i : PluginOf(i);
        if (plugin == null || _x.S.Def(plugin.App) is not { PluginCommands.Update.Count: > 0 } d)
        {
            return null;
        }

        var button = Btn(T.Get("update.button"), () => UpdateView.UpdatePlugin(_x, d, plugin, u), false, "arrow_sync");
        if (plugin != i)
        {
            ToolTip.SetTip(button, T.Get("update.viaPlugin", ("plugin", plugin.Name)));
        }

        return button;
    }
}
