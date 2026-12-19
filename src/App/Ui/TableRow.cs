// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Avalonia.Controls;

namespace AiStackprint.Ui;

/// <summary>A row: one control per column, optional click handler, and whether it is the current selection.</summary>
/// <param name="Enter">The row was just shown (its group opened): it fades in.</param>
/// <param name="Menu">Makes the row's right-click menu (Tags ›); null: none.</param>
internal record TableRow(Control[] Cells, Action? Click = null, bool Selected = false, bool Enter = false, Func<ContextMenu>? Menu = null);
