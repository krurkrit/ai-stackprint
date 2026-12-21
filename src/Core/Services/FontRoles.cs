// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>The font settings of the app (Settings › Appearance); the keys are the keys of <see cref="Settings.Fonts"/>.</summary>
public static class FontRoles
{
    public static readonly string Body = "body", Name = "name", Description = "description", PageTitle = "pageTitle", CardTitle = "cardTitle", Figure = "figure",
        TableHeader = "tableHeader", TableCell = "tableCell", Badge = "badge", ChartLabel = "chartLabel", MenuItem = "menuItem", MenuSection = "menuSection",
        Code = "code", Path = "path";

    private static readonly FontLimit _text = new()
    {
        Min = 12,
        Max = 18,
        Step = 1
    };
    private static readonly FontLimit _code = new()
    {
        Min = 10,
        Max = 18,
        Step = 1
    };
    private static readonly FontLimit _title = new()
    {
        Min = 12,
        Max = 28,
        Step = 1
    };
    private static readonly FontLimit _page = new()
    {
        Min = 16,
        Max = 48,
        Step = 1
    };
    private static readonly FontLimit _numbers = new()
    {
        Min = 16,
        Max = 64,
        Step = 1
    };
    private static readonly FontLimit _notes = new()
    {
        Min = 8,
        Max = 16,
        Step = 1
    };
    private static readonly FontLimit _fine = new()
    {
        Min = 8,
        Max = 14,
        Step = 1
    };
    private static readonly FontLimit _weights = new()
    {
        Min = 300,
        Max = 700,
        Step = 100
    };

    private static readonly FontLimit _path = new()
    {
        Min = 8,
        Max = 18,
        Step = 1
    };

    public static IReadOnlyList<FontRole> All { get; } =
    [
        new(Body, "Body", _text, _weights, false, "Inter", "Text, buttons and inputs", "Text"),
        new(Name, "Name", _text, _weights, false, "Inter", "Item names in rows, tables and lists", "Text"),
        new(Description, "Description", _notes, _weights, false, "Inter", "Hints, captions, legends and the line under a name", "Text"),
        new(PageTitle, "Page title", _page, _weights, false, "Inter", "Title of each page", "Titles"),
        new(CardTitle, "Card title", _title, _weights, false, "Inter", "Card and dialog titles", "Titles"),
        new(Figure, "Figure", _numbers, _weights, false, "Inter", "Big numbers on cards", "Titles"),
        new(TableHeader, "Table header", _notes, _weights, false, "Inter", "Column headers", "Tables and labels"),
        new(TableCell, "Table cell", _notes, _weights, false, "Inter", "Text in table cells", "Tables and labels"),
        new(Badge, "Badge", _notes, _weights, false, "Inter", "Chips, status pills and counts", "Tables and labels"),
        new(ChartLabel, "Chart label", _fine, _weights, false, "Inter", "Axis ticks and graph times", "Tables and labels"),
        new(MenuItem, "Menu item", _text, _weights, false, "Inter", "Side menu items", "Menu"),
        new(MenuSection, "Menu section", _fine, _weights, false, "Inter", "Side menu section labels", "Menu"),
        new(Code, "Log and code", _code, _weights, true, "JetBrains Mono", "Logs and the editor", "Code"),
        new(Path, "Path", _path, _weights, true, "JetBrains Mono", "Paths, commands and config keys", "Code"),
    ];

    public static FontRole? Find(string key) => All.FirstOrDefault(r => r.Key == key);

    public static string Label(string key) => Find(key)?.Label ?? key;
}
