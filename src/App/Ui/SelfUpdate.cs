// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Velopack;
using Velopack.Sources;

namespace AiStackprint.Ui;

/// <summary>
/// Installs a newer version of this app through Velopack, only after the user confirmed. Works for an installed copy (the Setup.exe, .pkg);
/// a portable copy, an AppImage or a build run from source has no installer to update, so <see cref="CanInstall"/> is false and the notice only links to the release page.
/// Asks GitHub only (release list, then the package); nothing about the user is sent. The package is checked by Velopack against the release's own file list.
/// </summary>
internal static class SelfUpdate
{
    private static Velopack.UpdateManager? _manager;

    /// <summary>The project's GitHub page, where Velopack reads the release list and downloads the package.</summary>
    public static string Source => $"https://github.com/{UpdateCheck.Repo}";

    /// <summary>Test seam: a folder of Velopack packages (what <c>vpk pack</c> writes) to update from instead of GitHub. Set by the environment variable <c>AISTACKPRINT_UPDATE_SOURCE</c>; see docs/testing.md.</summary>
    public static string? LocalSource => Environment.GetEnvironmentVariable("AISTACKPRINT_UPDATE_SOURCE") is { Length: > 0 } d && Directory.Exists(d) ? d : null;

    private static Velopack.UpdateManager Manager => _manager ??= new Velopack.UpdateManager(
        LocalSource is { } dir ? new SimpleFileSource(new DirectoryInfo(dir)) : new GithubSource(Source, null, false));

    /// <summary>This copy was put in place by the installer, so it can replace itself.</summary>
    public static bool CanInstall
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

    /// <summary>The newer package Velopack found for this copy; null when there is none.</summary>
    public static Task<UpdateInfo?> FindAsync() => Manager.CheckForUpdatesAsync();

    /// <summary>Downloads the package, reporting 0-100. Nothing changes on disk until <see cref="Restart"/>.</summary>
    public static Task DownloadAsync(UpdateInfo info, Action<int> progress, CancellationToken ct = default) =>
        Manager.DownloadUpdatesAsync(info, progress, ct);

    /// <summary>Closes the app, applies the downloaded package and starts the new version.</summary>
    public static void Restart(UpdateInfo info) => Manager.ApplyUpdatesAndRestart(info.TargetFullRelease);
}
