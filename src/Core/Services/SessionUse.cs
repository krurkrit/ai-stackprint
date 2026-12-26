// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>A <see cref="SessionSpan"/> with the file it came from, so a chart can open it in the log viewer.</summary>
/// <param name="Models">The models it used, as the log names them, with a line break between (text, so two equal sessions are equal); null for sessions archived before this was kept.</param>
public record SessionUse(string Path, string Project, DateTime Start, DateTime End, long Tokens, int Messages, double Active, string? Models = null)
{
    /// <summary>The minutes the session was in use (<see cref="SessionSpan.Active"/>).</summary>
    public double Minutes => Active;
}
