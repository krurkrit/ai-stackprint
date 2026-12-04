// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>One sub-agent's branch: the lane it is drawn in (1 and up; 0 is the main session) and its number (1 and up, in the order the agents start; 0 = main).</summary>
public readonly record struct Branch(int Lane, int Agent);
