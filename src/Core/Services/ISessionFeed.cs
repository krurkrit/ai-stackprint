// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>
/// A session parsed in pieces: the lines of a file, then the lines written to it after. The steps are the same as one <see cref="ILogParser.Parse"/> of all the lines,
/// and each piece's steps keep their line in the file (counted after the lines given before). Not thread-safe: one piece at a time.
/// </summary>
public interface ISessionFeed
{
    /// <summary>Parses more lines.</summary>
    /// <returns>The index of the first step that is new or changed: the number of steps before this call, or less when an earlier step changed (Codex puts a reply's tokens on it later).</returns>
    int Add(IEnumerable<ReadOnlyMemory<byte>> lines);

    /// <summary>The session so far, as a copy (the feed keeps changing its own lists).</summary>
    Session Snapshot();

    /// <summary>
    /// The steps made since the last call, which the feed then forgets: a search keeps only its matches, not the whole session. The counts go on; a token count
    /// written after its reply was taken is not put on it (Codex).
    /// </summary>
    List<LogEntry> Take();
}
