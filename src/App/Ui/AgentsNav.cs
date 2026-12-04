// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Ui;

/// <summary>What the summary can do about sub-agents outside the part shown: load the stretch around the newest earlier one, or go back to the end of the session.</summary>
internal sealed record AgentsNav(Action? Earlier, Action? Back);
