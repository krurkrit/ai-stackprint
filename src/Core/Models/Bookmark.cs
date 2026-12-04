// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Models;

/// <summary>What the app remembers on this machine (state.json): not a preference, never exported.</summary>
/// <summary>A step of a log file you starred or wrote a note on (the file and the step's line in it).</summary>
public class Bookmark
{
    public string File { get; set; } = "";
    public long Line { get; set; }
    public bool Starred { get; set; }
    public string? Note { get; set; }
    public string Preview { get; set; } = "";   // the step's text on one line, to find it in the list
    public DateTime Saved { get; set; }
}
