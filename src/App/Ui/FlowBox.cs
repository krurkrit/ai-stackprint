// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Ui;

/// <summary>A labelled box around nodes; <paramref name="Strong"/> uses the accent color, else the muted one; <paramref name="Arrows"/> puts an arrow between its nodes.</summary>
internal sealed record FlowBox(string Label, bool Strong, bool Arrows, params FlowNode[] Nodes) : FlowNode;
