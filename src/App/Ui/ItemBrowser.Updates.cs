// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// The Version column and Update button of the Plugins and Skills pages: what the daily check (<see cref="UpdateChecker"/>) found. A skill from a plugin follows
/// its plugin; a skill whose folder is a git clone has its own result (<see cref="GitSkillUpdates"/>), and the Skills page's Source column says which.
/// </summary>
internal partial class ItemBrowser
{
    internal const string NotChecked = "Not checked";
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

        return i.Kind == "Skill" && RepoOf(i) is { } repo ? _x.S.Updates.Find("Skill", i.App, repo.Folder) : null;
    }

    /// <summary>Shows only the rows with a newer version (the Dashboard's Updates card); the search and the other filters are cleared.</summary>
    public void OnlyUpdates()
    {
        Reset();
        _filter.Bar.Only("Updates", UpdateStatus.Available);
    }

    /// <summary>The filter value: its status, or Not checked.</summary>
    private string UpdateStatusOf(Item i) => UpdateOf(i)?.Status ?? NotChecked;

    /// <summary>Where a skill came from: its plugin, its git clone, or nothing recorded.</summary>
    private Control SourceCell(Item i)
    {
        if (i.Plugin != null)
        {
            return Txt($"plugin {i.Plugin}" + (PluginOf(i)?.Version is { Length: > 0 } v ? " " + v : ""), TextSize.Description).With(t => t.TextWrapping = Avalonia.Media.TextWrapping.Wrap);
        }

        return RepoOf(i) is { } repo
            ? Txt(GitSkillUpdates.SourceOf(repo), TextSize.Description).With(t => t.TextWrapping = Avalonia.Media.TextWrapping.Wrap)
            : Txt("none recorded", TextSize.Description, false, Muted);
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

        var shown = i.Kind == "Plugin" ? i.Version : u?.Installed ?? (i.Kind == "Skill" ? PluginOf(i)?.Version ?? RepoOf(i)?.Commit : null);
        return (shown is { Length: > 0 } s ? Txt(git || RepoOf(i) != null ? GitRepo.Short(s) : s, TextSize.Description) : Txt("–", TextSize.Description, false, Muted)).With(t =>   // "–" like every empty value
        {
            if (u is { Status: UpdateStatus.Unknown })
            {
                ToolTip.SetTip(t, "Cannot check: " + u.Why);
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
            var why = u.Changes switch { null => "Cannot update: its git index cannot be read.", 0 => null, 1 => "Cannot update: 1 file has your own changes.", var n => $"Cannot update: {n} files have your own changes." };
            var b = Btn("Update", () => UpdateView.UpdateSkill(_x, i, u), false, "arrow_sync");
            b.IsEnabled = why == null;
            ToolTip.SetTip(b, why ?? $"Pull {GitRepo.Short(u.Latest)} into this skill's folder");
            ToolTip.SetShowOnDisabled(b, true);
            return b;
        }

        var plugin = i.Kind == "Plugin" ? i : PluginOf(i);
        if (plugin == null || _x.S.Def(plugin.App) is not { PluginCommands.Update.Count: > 0 } d)
        {
            return null;
        }

        var button = Btn("Update", () => UpdateView.UpdatePlugin(_x, d, plugin, u), false, "arrow_sync");
        if (plugin != i)
        {
            ToolTip.SetTip(button, $"Update the plugin {plugin.Name}, which brings this skill");
        }

        return button;
    }
}
