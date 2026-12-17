// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Velopack;
using Velopack.Sources;

namespace AiStackprint.Ui;

/// <summary>
/// The real <see cref="IAppUpdater"/>: Velopack, reading the release list and the package from the project's GitHub page (or <see cref="SelfUpdate.LocalSource"/>).
/// The package is checked by Velopack against the release's own file list. Velopack also applies a downloaded package at the next start, if the app ended before it could.
/// </summary>
internal sealed class VelopackUpdater : IAppUpdater
{
    private UpdateManager? _manager;
    private UpdateInfo? _found;

    private UpdateManager Manager => _manager ??= new UpdateManager(
        SelfUpdate.LocalSource is { } dir ? new SimpleFileSource(new DirectoryInfo(dir)) : new GithubSource(SelfUpdate.Source, null, false));

    public bool CanInstall
    {
        get
        {
            try
            {
                return Manager.IsInstalled;
            }
            catch (Exception e) when (e is InvalidOperationException or IOException or NotSupportedException)
            {
                return false;
            }
        }
    }

    public async Task<Version?> FindAsync()
    {
        _found = await Manager.CheckForUpdatesAsync();
        return _found?.TargetFullRelease.Version is { } v ? new Version(v.Major, v.Minor, v.Patch) : null;
    }

    public Task DownloadAsync(Action<int> progress, CancellationToken ct) =>
        Manager.DownloadUpdatesAsync(_found ?? throw new InvalidOperationException("No update package was found for this copy."), progress, ct);

    public void Restart() => Manager.ApplyUpdatesAndRestart(_found?.TargetFullRelease);

    public void ApplyOnExit() => Manager.WaitExitThenApplyUpdates(_found?.TargetFullRelease, silent: true, restart: false);
}
