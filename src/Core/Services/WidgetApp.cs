// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>
/// One app's block in the widget. <paramref name="Stale"/>: the last reading is kept while a new one fails; the title then says when it was taken
/// (<paramref name="At"/>) and <paramref name="Status"/> says why.
/// </summary>
public record WidgetApp(string Id, string Name, string? Plan, List<WidgetRow> Rows, DateTime At, bool Stale, string? Status);
