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
    private UpdateInfo? _found;
    private UpdateManager? _manager, _back;

    private IUpdateSource? _source;

    private IUpdateSource Source => _source ??=
        SelfUpdate.LocalSource is { } dir ? new SimpleFileSource(new DirectoryInfo(dir)) : new GithubSource(SelfUpdate.Source, null, false);

    /// <summary>The channel the release workflow publishes this platform's packages on (Windows only for now: <c>vpk upload -c win</c>).</summary>
    private static string Channel => OperatingSystem.IsWindows() ? "win" : OperatingSystem.IsMacOS() ? "osx" : "linux";

    private UpdateManager Manager => _manager ??= new UpdateManager(Source);

    /// <summary>The manager for Go back: the only one that may install a lower version, so a check for updates never does.</summary>
    private UpdateManager Back => _back ??= new UpdateManager(Source, new UpdateOptions { AllowVersionDowngrade = true });

    private UpdateManager Active => _found?.IsDowngrade == true ? Back : Manager;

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

    private async Task<List<(Version Version, VelopackAsset Asset)>> PublishedAsync()
    {
        var feed = await Source.GetReleaseFeed(Velopack.Logging.NullVelopackLogger.Instance, null, Channel, null, null);
        return [.. feed.Assets.Where(a => a.Type == VelopackAssetType.Full).Select(a => (new Version(a.Version.Major, a.Version.Minor, a.Version.Patch), a))];
    }

    public async Task<IReadOnlyList<Version>> EarlierAsync() => Services.VersionChange.Earlier((await PublishedAsync()).Select(p => p.Version), Services.UpdateCheck.Current);

    public async Task<Version?> FindEarlierAsync(Version target)
    {
        var asset = (await PublishedAsync()).FirstOrDefault(p => p.Version == target).Asset;
        if (asset == null)
        {
            return null;
        }

        _found = new UpdateInfo(asset, true, null!, []);   // no delta to an older version: the whole package
        return target;
    }

    public Task DownloadAsync(Action<int> progress, CancellationToken ct) =>
        Active.DownloadUpdatesAsync(_found ?? throw new InvalidOperationException("No update package was found for this copy."), progress, ct);

    public void Restart() => Active.ApplyUpdatesAndRestart(_found?.TargetFullRelease);

    public void ApplyOnExit() => Active.WaitExitThenApplyUpdates(_found?.TargetFullRelease, silent: true, restart: false);
}
