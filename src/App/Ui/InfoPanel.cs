// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Avalonia.Controls;

namespace AiStackprint.Ui;

/// <summary>The content of an ⓘ pop-up: what it explains, under the title <see cref="Heading"/>.</summary>
internal sealed class InfoPanel(string heading) : StackPanel
{
    public string Heading { get; } = heading;
}
