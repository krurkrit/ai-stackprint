// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Ui;

/// <summary>What <see cref="SelfUpdate"/> needs from the installer: <see cref="VelopackUpdater"/>, or a fake in tests (no network, nothing replaced).</summary>
internal interface IAppUpdater
{
    /// <summary>This copy was put in place by the installer, so it can replace itself.</summary>
    bool CanInstall { get; }

    /// <summary>The version of the newer package for this copy, remembered for <see cref="DownloadAsync"/>; null when there is none.</summary>
    Task<Version?> FindAsync();

    /// <summary>Downloads the package <see cref="FindAsync"/> found, reporting 0-100. Nothing changes on disk where the app is installed.</summary>
    Task DownloadAsync(Action<int> progress, CancellationToken ct);

    /// <summary>The versions below this copy's that the project still publishes on GitHub, newest first (Go back). One call, made on a click.</summary>
    Task<IReadOnlyList<Version>> EarlierAsync();

    /// <summary>Remembers the package of an earlier version for <see cref="DownloadAsync"/>, <see cref="Restart"/> and <see cref="ApplyOnExit"/>; null when it is not published.</summary>
    Task<Version?> FindEarlierAsync(Version target);

    /// <summary>Closes the app at once, applies the downloaded package and starts the new version.</summary>
    void Restart();

    /// <summary>Starts the installer's updater, which waits for this process to end, then applies the downloaded package without opening the app.</summary>
    void ApplyOnExit();
}
