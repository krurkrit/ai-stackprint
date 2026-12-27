// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>The kinds of change AI Stackprint records (<see cref="ChangeRecord.Kind"/>); each is also the start of its backup folder's name.</summary>
public static class ChangeKind
{
    /// <summary>A config file saved or created (the config editor, the AGENTS.md export, a Health fix).</summary>
    public const string Config = "config";
    public const string SkillAdd = "skill-add";
    public const string SkillRemove = "skill-remove";

    /// <summary>A cloned skill updated by <c>git pull</c>.</summary>
    public const string SkillUpdate = "skill-update";

    /// <summary>An Agents sync write, replace or copy.</summary>
    public const string Sync = "sync";
    public const string Import = "import";

    /// <summary>Log files moved to the Recycle Bin or Trash (nothing to restore from here).</summary>
    public const string Trash = "trash";

    /// <summary>A plugin installed, removed or updated by its app's own command (no backup).</summary>
    public const string PluginInstall = "plugin-install";
    public const string PluginRemove = "plugin-remove";
    public const string PluginUpdate = "plugin-update";

    /// <summary>An MCP server removed by its app's own command (a copy of the file as it was).</summary>
    public const string ServerRemove = "server-remove";

    /// <summary>An app updated by its own update command (no backup).</summary>
    public const string AppUpdate = "app-update";

    /// <summary>Going back to an earlier AI Stackprint release: the settings and state files as they were.</summary>
    public const string VersionChange = "version";

    /// <summary>A restore of another change (it can itself be undone).</summary>
    public const string Restore = "restore";
}
