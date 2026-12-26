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
