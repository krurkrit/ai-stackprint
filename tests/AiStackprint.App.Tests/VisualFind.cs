// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;
using AiStackprint.Ui;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Styling;
using Avalonia.VisualTree;

using Xunit;

namespace AiStackprint.App.Tests;

internal static class VisualFind
{
    public static List<T> GetVisualDescendantsOf<T>(this Visual v) => [.. Avalonia.VisualTree.VisualExtensions.GetVisualDescendants(v).OfType<T>()];
}
