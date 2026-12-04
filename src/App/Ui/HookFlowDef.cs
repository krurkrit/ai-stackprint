// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Ui;

/// <summary>The hook events of one app: the main order, and the events outside it (each with when it fires).</summary>
/// <param name="AppIds">The apps whose hooks this flow describes (hooks of these apps get the "yours" label).</param>
/// <param name="Note">Said under the diagram: what the app's documentation leaves open.</param>
internal sealed record HookFlowDef(string Label, string[] AppIds, FlowNode[] Main, (string Event, string When)[] Other, string? Note = null);
