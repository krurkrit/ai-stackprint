// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

namespace AiStackprint.Ui;

/// <summary>A step to keep in place when a view replaces another: its file, line and which of the steps on that line, and its height in the view.</summary>
internal sealed record Anchor(string? Source, long Line, int Nth, double Y)
{
    public int IndexIn(List<LogEntry> steps)
    {
        var n = 0;
        for (var i = 0; i < steps.Count; i++)
        {
            if (steps[i].Line == Line && string.Equals(steps[i].Source, Source, StringComparison.OrdinalIgnoreCase) && n++ == Nth)
            {
                return i;
            }
        }

        return -1;
    }
}
