// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>The files export reads and import writes; tests use a temp folder.</summary>
/// <param name="Usage">The folder of the usage archive (<see cref="UsageArchive"/>); null: the archive is not part of it.</param>
/// <param name="Tags">Your tags (<see cref="TagStore"/>): exported and imported with the projects; null: left out.</param>
public sealed record DataFiles(string Settings, string Models, string Apps, string Projects, string Backups, string Home, string? Usage = null, string? Tags = null)
{
    public static DataFiles Mine => new(SettingsStore.File, ModelCatalog.OverridesFile, AppCatalog.UserFile, ProjectStore.File, DataFolder.Backups, PathUtil.Home, Path.Combine(DataFolder.Root, "usage"), TagStore.File);
}
