// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

namespace AiStackprint.Models;

/// <summary>What Settings › Language is doing, kept here because the page is built again while it runs. Changed on the UI thread only.</summary>
public class LanguageState
{
    /// <summary>The list is being read.</summary>
    public bool Checking { get; set; }
    /// <summary>What the last check of this run found.</summary>
    public LanguageResult? Checked { get; set; }
    /// <summary>Ids of the languages being downloaded.</summary>
    public HashSet<string> Downloading { get; } = [];
    /// <summary>Why the last download of a language failed, by id.</summary>
    public Dictionary<string, Phrase> Failed { get; } = [];
    /// <summary>The downloaded languages GitHub has another version of: the dot in the menu and the line on the Dashboard.</summary>
    public IReadOnlyList<LanguagePack> Updates { get; set; } = [];
}
