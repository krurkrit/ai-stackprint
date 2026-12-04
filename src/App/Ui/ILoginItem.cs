// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Ui;

/// <summary>Starts the app in the tray at login. Tests replace <see cref="LoginItem.Current"/> with a fake, so they never touch the registry or the user's folders.</summary>
internal interface ILoginItem
{
    bool IsOn { get; }
    /// <summary>Writes the entry (<paramref name="exe"/> <c>--tray</c>) or removes it.</summary>
    void Set(bool on, string exe);
}
