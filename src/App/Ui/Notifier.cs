// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

namespace AiStackprint.Ui;

/// <summary>
/// Windows: a toast (Action Center) whose buttons open <c>aistackprint:</c> links, which start the app and reach the running copy through <see cref="SingleInstance"/>.
/// macOS and Linux, and Windows when a toast cannot be shown: <see cref="AlertPopup"/>, our own small window at the bottom right.
/// </summary>
internal static partial class Notifier
{
    public static INotifier Current { get; set; } = OperatingSystem.IsWindows() ? new WindowsToast(new PopupNotifier()) : new PopupNotifier();

    /// <summary>The link a click opens: the app's usage page (Usage › app) (the window as it was left when <paramref name="appId"/> is empty), or pausing alerts.</summary>
    public static string OpenLink(string appId) => appId == "" ? $"{SingleInstance.Protocol}:open" : $"{SingleInstance.Protocol}:open/Usage:{Uri.EscapeDataString(appId)}";

    /// <summary>The link a click on the alert opens: its page (a project), else the app's usage page.</summary>
    public static string OpenLink(Alert a) => a.Page is { } page ? $"{SingleInstance.Protocol}:open/{Uri.EscapeDataString(page)}" : OpenLink(a.AppId);

    /// <summary>The message a click on our own pop-up hands to the app (<see cref="SingleInstance.Message"/>).</summary>
    public static string OpenMessage(Alert a) => a.Page is { } page ? "show " + page : a.AppId == "" ? "show" : "show Usage:" + a.AppId;

    public const string PauseLink = SingleInstance.Protocol + ":pause";

    /// <summary>Our own pop-up: used where there is no system notifier we can reach.</summary>
    internal sealed class PopupNotifier : INotifier
    {
        public void Register(bool on) { }

        public void Show(Alert a) => AlertPopup.Show(a, m => Message?.Invoke(m));
    }

    /// <summary>Where a pop-up's buttons go: <see cref="AppHost.Message"/>.</summary>
    public static Action<string>? Message { get; set; }
}
