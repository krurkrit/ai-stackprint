// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>Turns a session log (JSON lines) into readable steps. To support a new format: add a class and list it in LogParsers.All.</summary>
public interface ILogParser
{
    string Format { get; }
    Session Parse(IEnumerable<ReadOnlyMemory<byte>> lines);

    /// <summary>The same counts <see cref="SessionCounts.Of"/> gives for <see cref="Parse"/>, without building the steps' text: a format may count more cheaply.</summary>
    SessionCounts Count(IEnumerable<ReadOnlyMemory<byte>> lines) => SessionCounts.Of(Parse(lines));

    /// <summary>A parse that can be given the lines in pieces (a file read, then what is written to it after); null for a format that is read whole each time.</summary>
    ISessionFeed? Feed() => null;

    /// <summary>Billed responses in the session (for the Usage card). Formats without usage data return nothing.</summary>
    IEnumerable<UsageEvent> Usage(IEnumerable<ReadOnlyMemory<byte>> lines) => [];

    /// <summary>Usage of one file. Line formats read its newest <see cref="LogSummary.SessionBytes"/>; a database reads it whole.</summary>
    IEnumerable<UsageEvent> UsageFile(string path) => Usage(LogReader.Utf8Lines(path, LogSummary.SessionBytes));

    /// <summary>True when <see cref="UsageFile"/> reads the whole file itself (a database): no size cap, no limit readings.</summary>
    bool WholeFile => false;

    /// <summary>Lines changed: the lines the agent added and removed in files by its successful edits. Formats whose logs do not show edits return nothing.</summary>
    IEnumerable<LineEdit> Edits(IEnumerable<ReadOnlyMemory<byte>> lines) => [];

    /// <summary>The kinds of <see cref="ItemUse"/> the log shows (<see cref="Uses"/>); none: it does not say what was used.</summary>
    IReadOnlySet<string> UseKinds => new HashSet<string>();

    /// <summary>The uses are worked out from what the agent opened or ran, not logged as such.</summary>
    bool EstimatesUses => false;

    /// <summary>What was used in the session, or in the part of it that was added since the last read.</summary>
    /// <param name="at">Where the last read ended: new at first.</param>
    List<ItemUse> Uses(IEnumerable<ReadOnlyMemory<byte>> lines, UseCursor at) => [];

    /// <summary>Usage-limit readings the app wrote into the log (used % per window, reset time). Formats without them return nothing.</summary>
    IEnumerable<LimitSample> Limits(IEnumerable<ReadOnlyMemory<byte>> lines) => [];
}
