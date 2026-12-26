// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Reflection;

using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;

using Xunit.v3;

[assembly: AiStackprint.App.Tests.CloseWindows]

namespace AiStackprint.App.Tests;

/// <summary>
/// Closes the windows a test left open. One app serves every test, and each change of theme or fonts restyles every open window:
/// with the windows of all earlier tests still open, the same test took 20 times longer late in the run than alone.
/// </summary>
[AttributeUsage(AttributeTargets.Assembly)]
internal sealed class CloseWindowsAttribute : BeforeAfterTestAttribute
{
    private static readonly List<Window> _open = [];

    /// <summary>Notes every window that opens from now on; called once, when the test app is built.</summary>
    internal static void Watch()
    {
        Window.WindowOpenedEvent.AddClassHandler<Window>((w, _) =>
        {
            if (!_open.Contains(w))   // a window hidden in the tray opens again
            {
                _open.Add(w);
            }
        }, RoutingStrategies.Direct);
        Window.WindowClosedEvent.AddClassHandler<Window>((w, _) => _open.Remove(w), RoutingStrategies.Direct);
    }

    public override void After(MethodInfo methodUnderTest, IXunitTest test)
    {
        if (_open.Count > 0 && Dispatcher.UIThread.CheckAccess())   // a plain test runs on another thread and opens none
        {
            foreach (var w in _open.ToArray().Reverse())
            {
                w.Close();
            }

            Dispatcher.UIThread.RunJobs();
        }
    }
}
