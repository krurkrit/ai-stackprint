// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <param name="Owner">Who made the step: main (lane 0, agent 0) or a sub-agent's branch. Its dot is drawn in that lane.</param>
/// <param name="Open">Branches that are open on this row (a line runs through it): the owner's own and every other running agent's; a lane that is not the step's own shows only the line, no dot.</param>
/// <param name="Forks">Branches that leave the main line on this row (the agent is started here).</param>
/// <param name="Joins">Branches that rejoin the main line on this row (the main session picks up the result here).</param>
public sealed record GraphRow(Branch Owner, Branch[] Open, Branch[] Forks, Branch[] Joins);
