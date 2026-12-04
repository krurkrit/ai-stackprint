// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Ui;

/// <summary>One card: the events it holds and what happens there (the tooltip).</summary>
internal sealed record FlowStep(string[] Events, string Hint) : FlowNode;
