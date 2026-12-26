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
        new(Body, Phrase.Of("fonts.body"), _text, _weights, false, "Inter", Phrase.Of("fonts.body.note"), "Text"),
        new(Name, Phrase.Of("fonts.name"), _text, _weights, false, "Inter", Phrase.Of("fonts.name.note"), "Text"),
        new(Description, Phrase.Of("fonts.description"), _notes, _weights, false, "Inter", Phrase.Of("fonts.description.note"), "Text"),
        new(Path, Phrase.Of("fonts.path"), _path, _weights, false, "Inter", Phrase.Of("fonts.path.note"), "Text"),
        new(Code, Phrase.Of("fonts.code"), _code, _weights, true, "JetBrains Mono", Phrase.Of("fonts.code.note"), "Text"),
        new(PageTitle, Phrase.Of("fonts.pageTitle"), _page, _weights, false, "Inter", Phrase.Of("fonts.pageTitle.note"), "Titles"),
        new(CardTitle, Phrase.Of("fonts.cardTitle"), _title, _weights, false, "Inter", Phrase.Of("fonts.cardTitle.note"), "Titles"),
        new(Figure, Phrase.Of("fonts.figure"), _numbers, _weights, false, "Inter", Phrase.Of("fonts.figure.note"), "Titles"),
        new(TableHeader, Phrase.Of("fonts.tableHeader"), _notes, _weights, false, "Inter", Phrase.Of("fonts.tableHeader.note"), "Tables and labels"),
        new(TableCell, Phrase.Of("fonts.tableCell"), _notes, _weights, false, "Inter", Phrase.Of("fonts.tableCell.note"), "Tables and labels"),
        new(Badge, Phrase.Of("fonts.badge"), _notes, _weights, false, "Inter", Phrase.Of("fonts.badge.note"), "Tables and labels"),
        new(ChartLabel, Phrase.Of("fonts.chartLabel"), _fine, _weights, false, "Inter", Phrase.Of("fonts.chartLabel.note"), "Tables and labels"),
        new(MenuItem, Phrase.Of("fonts.menuItem"), _text, _weights, false, "Inter", Phrase.Of("fonts.menuItem.note"), "Menu"),
        new(MenuSection, Phrase.Of("fonts.menuSection"), _fine, _weights, false, "Inter", Phrase.Of("fonts.menuSection.note"), "Menu"),
    ];

    public static FontRole? Find(string key) => All.FirstOrDefault(r => r.Key == key);

    public static Phrase Label(string key) => Find(key)?.Label ?? Phrase.Raw(key);
}
