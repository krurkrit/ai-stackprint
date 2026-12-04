// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Avalonia.Controls;

namespace AiStackprint.Ui;

/// <summary>
/// A column: header text, a Grid width ("2*", "120"), right alignment for numbers, and a minimum width for a star column
/// (short values like an app name or version would otherwise break mid-word in a narrow window). Use star or pixel widths so rows line up.
/// </summary>
/// <param name="Help">Builds the content of the ⓘ pop-up after the header text (see <see cref="HeaderHelp"/>); null: no ⓘ.</param>
/// <param name="HelpOpen">Instead of a pop-up, the ⓘ opens something bigger (a dialog) by itself; wins over <paramref name="Help"/>.</param>
internal record Col(string Head, string Width, bool Right = false, double Min = 0, Func<Control>? Help = null, Action? HelpOpen = null);
