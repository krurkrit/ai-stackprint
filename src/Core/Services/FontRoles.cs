// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>The font settings of the app (Settings › Appearance); the keys are the keys of <see cref="Settings.Fonts"/>.</summary>
public static class FontRoles
{
    public static readonly string Body = "body", Emphasis = "emphasis", Heading = "heading", Page = "page", Numbers = "numbers", Notes = "notes", Fine = "fine", Menu = "menu", Log = "log";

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

    public static IReadOnlyList<FontRole> All { get; } =
    [
        new(Body, "Body", _text, _weights, false, "Inter", "Text everywhere"),
        new(Emphasis, "Emphasis", _text, _weights, false, "Inter", "Names and labels in rows and tables"),
        new(Heading, "Headings", _title, _weights, false, "Inter", "Card titles; section titles are a step larger"),
        new(Page, "Page title", _page, _weights, false, "Inter", "The title at the top of each page"),
        new(Numbers, "Numbers", _numbers, _weights, false, "Inter", "Big figures on cards"),
        new(Notes, "Notes", _notes, _weights, false, "Inter", "Hints, captions, table cells and legends"),
        new(Fine, "Fine print", _fine, _weights, false, "Inter", "Axis ticks and badges"),
        new(Menu, "Side menu", _text, _weights, false, "Inter", "Side menu items"),
        new(Log, "Code & logs", _code, _weights, true, "JetBrains Mono", "Logs and the config editor"),
    ];

    public static FontRole? Find(string key) => All.FirstOrDefault(r => r.Key == key);

    public static string Label(string key) => Find(key)?.Label ?? key;
}
