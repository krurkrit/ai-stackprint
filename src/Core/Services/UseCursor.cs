// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>What <see cref="ILogParser.Uses"/> must know of the part of a log read before.</summary>
public sealed class UseCursor
{
    /// <summary>The project the session was started in; empty until the start of the file said it.</summary>
    public string Project { get; set; } = "";

    /// <summary>The time of the last hook run counted. Hook runs are summed by the hour (there are many), so what is read twice is told by its time, not by an id.</summary>
    public DateTime HooksTo { get; set; }
}
