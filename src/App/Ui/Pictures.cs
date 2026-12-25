// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Ui;

/// <summary>Where a previewed document's images come from.</summary>
/// <param name="File">The local file of a source, or null when it may not be read.</param>
/// <param name="Web">Web images are fetched (the Load web images setting).</param>
/// <param name="Allow">Asks to turn that setting on; null when it cannot be asked here.</param>
internal sealed record Pictures(Func<string, string?> File, bool Web, Action? Allow = null);
