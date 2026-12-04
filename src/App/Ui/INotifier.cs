// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

namespace AiStackprint.Ui;

/// <summary>Sends limit alerts to the local system's notifications. Nothing is sent anywhere else. Tests replace <see cref="Notifier.Current"/> with a fake.</summary>
internal interface INotifier
{
    /// <summary>Registers (or removes) what the system needs to show and route the app's notifications: on Windows the app id and the <c>aistackprint:</c> link.</summary>
    void Register(bool on);
    void Show(Alert a);
}
