// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

namespace AiStackprint.Ui;

/// <summary>Names on screen of the values the skill and plugin filters compare: who can start a skill, where it came from, its update status.</summary>
internal static class ItemNames
{
    /// <summary>A value of <see cref="SkillMatch.Label"/>.</summary>
    public static string Invoked(string value) => value switch
    {
        "Agent only" => T.Get("help.invokedBy.agent"),
        "User only" => T.Get("help.invokedBy.user"),
        "Agent and User" => T.Get("help.invokedBy.both"),
        _ => value
    };

    /// <summary>A value of <see cref="SkillMatch.From"/>: a plugin's name stays as it is.</summary>
    public static string From(string value) => value switch
    {
        "Bundled" => T.Get("library.from.bundled"),
        "Folder" => T.Get("library.from.folder"),
        _ => value
    };

    /// <summary>One thing of a kind (<see cref="Models.Item.Kind"/>, <see cref="Change.Kind"/>, <see cref="UpdateItem.Kind"/>).</summary>
    public static string Kind(string value) => value switch
    {
        "App" => T.Get("column.app"),
        "Plugin" => T.Get("library.column.plugin"),
        "Skill" => T.Get("library.column.skill"),
        "Command" => T.Get("library.column.command"),
        "Agent" => T.Get("library.column.agent"),
        "Config" => T.Get("kind.config"),
        "MCP server" => T.Get("kind.mcp"),
        "LSP server" => T.Get("kind.lsp"),
        "Hook" => T.Get("kind.hook"),
        _ => value
    };

    /// <summary>A kind as the name of a list: "Plugins"; also a part a plugin adds (<see cref="PluginParts"/>).</summary>
    public static string Kinds(string value) => value switch
    {
        "App" => T.Get("kind.apps"),
        "Plugin" => T.Get("kind.plugins"),
        "Skill" or "skills" => T.Get("kind.skills"),
        "Command" or "commands" => T.Get("kind.commands"),
        "Agent" or "agents" => T.Get("kind.agents"),
        "Server" => T.Get("kind.servers"),
        "hooks" => T.Get("kind.hooks"),
        "mcp" => T.Get("kind.mcps"),
        "lsp" => T.Get("kind.lsps"),
        _ => value
    };

    /// <summary>What a config file is (the description the scan gives it).</summary>
    public static string Config(string value) => value switch
    {
        "Settings" => T.Get("settings.title"),
        "MCP servers" => T.Get("kind.mcps"),
        "Ignore" => T.Get("kind.ignore"),
        "Hooks" => T.Get("kind.hooks"),
        "Instructions" => T.Get("sync.kind.instructions"),
        _ => value
    };

    /// <summary>An author; skills with none are yours, "Local" as a search value.</summary>
    public static string Author(string value) => value == Services.ItemAuthor.Local ? T.Get("level.local") : value;

    /// <summary>What a context report counts in, after a number.</summary>
    public static string Unit(string value) => value switch
    {
        "bytes" => T.Get("unit.bytes"),
        "characters" => T.Get("unit.characters"),
        _ => value
    };

    /// <summary>An effort level as the log or the settings write it; null when none is recorded.</summary>
    public static string Effort(string? level) => level switch
    {
        null => T.Get("effort.notRecorded"),
        "low" => T.Get("effort.low"),
        "medium" => T.Get("effort.medium"),
        "high" => T.Get("effort.high"),
        "xhigh" => T.Get("effort.xhigh"),
        "max" => T.Get("effort.max"),
        _ => Services.Effort.Name(level)
    };

    /// <summary>A kind of file in <see cref="LineCount.Kinds"/>.</summary>
    public static string LineKind(string value) => value switch
    {
        LineCount.Code => T.Get("lines.kind.code"),
        LineCount.Docs => T.Get("lines.kind.docs"),
        LineCount.Config => T.Get("lines.kind.config"),
        LineCount.Other => T.Get("lines.kind.other"),
        _ => value
    };

    /// <summary>A value of the Used filter.</summary>
    public static string Used(string value) => value switch
    {
        UseCells.Used => T.Get("uses.used"),
        UseCells.NotUsed => T.Get("uses.notUsed"),
        UseCells.NotKnown => T.Get("uses.notKnown"),
        _ => value
    };

    /// <summary>A value of <see cref="UpdateStatus"/>, or <see cref="ItemBrowser.NotChecked"/>.</summary>
    public static string Update(string value) => value switch
    {
        UpdateStatus.Available => T.Get("update.available"),
        UpdateStatus.UpToDate => T.Get("update.upToDate"),
        UpdateStatus.Unknown => T.Get("update.cannotCheck"),
        ItemBrowser.NotChecked => T.Get("update.notChecked"),
        _ => value
    };
}
