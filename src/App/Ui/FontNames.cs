// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

namespace AiStackprint.Ui;

/// <summary>The font settings (<see cref="FontRoles"/>) as shown in Settings › Appearance.</summary>
internal static class FontNames
{
    public static string Label(string key) => key switch
    {
        "body" => T.Get("fonts.body"),
        "name" => T.Get("fonts.name"),
        "description" => T.Get("fonts.description"),
        "path" => T.Get("fonts.path"),
        "code" => T.Get("fonts.code"),
        "pageTitle" => T.Get("fonts.pageTitle"),
        "cardTitle" => T.Get("fonts.cardTitle"),
        "figure" => T.Get("fonts.figure"),
        "tableHeader" => T.Get("fonts.tableHeader"),
        "tableCell" => T.Get("fonts.tableCell"),
        "badge" => T.Get("fonts.badge"),
        "chartLabel" => T.Get("fonts.chartLabel"),
        "menuItem" => T.Get("fonts.menuItem"),
        "menuSection" => T.Get("fonts.menuSection"),
        _ => key
    };

    /// <summary>What the setting is for, in one line.</summary>
    public static string Note(string key) => key switch
    {
        "body" => T.Get("fonts.body.note"),
        "name" => T.Get("fonts.name.note"),
        "description" => T.Get("fonts.description.note"),
        "path" => T.Get("fonts.path.note"),
        "code" => T.Get("fonts.code.note"),
        "pageTitle" => T.Get("fonts.pageTitle.note"),
        "cardTitle" => T.Get("fonts.cardTitle.note"),
        "figure" => T.Get("fonts.figure.note"),
        "tableHeader" => T.Get("fonts.tableHeader.note"),
        "tableCell" => T.Get("fonts.tableCell.note"),
        "badge" => T.Get("fonts.badge.note"),
        "chartLabel" => T.Get("fonts.chartLabel.note"),
        "menuItem" => T.Get("fonts.menuItem.note"),
        "menuSection" => T.Get("fonts.menuSection.note"),
        _ => ""
    };

    public static string Group(string group) => group switch
    {
        "Text" => T.Get("fonts.group.text"),
        "Titles" => T.Get("fonts.group.titles"),
        "Tables and labels" => T.Get("fonts.group.tables"),
        "Menu" => T.Get("fonts.group.menu"),
        _ => group
    };
}
