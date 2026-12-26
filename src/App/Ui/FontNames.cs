// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

namespace AiStackprint.Ui;

/// <summary>The font settings (<see cref="FontRoles"/>) as shown in Settings › Appearance.</summary>
internal static class FontNames
{
    public static string Label(string key) => T.Get(FontRoles.Label(key));

    /// <summary>What the setting is for, in one line.</summary>
    public static string Note(string key) => T.Said(FontRoles.Find(key)?.Note);

    public static string Group(string group) => group switch
    {
        "Text" => T.Get("fonts.group.text"),
        "Titles" => T.Get("fonts.group.titles"),
        "Tables and labels" => T.Get("fonts.group.tables"),
        "Menu" => T.Get("fonts.group.menu"),
        _ => group
    };
}
