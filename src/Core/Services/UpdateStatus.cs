// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>The three outcomes of a check for one item, as shown and filtered.</summary>
public static class UpdateStatus
{
    public const string Available = "Update available", UpToDate = "Up to date", Unknown = "Cannot check";
    public static readonly string[] All = [Available, UpToDate, Unknown];

    /// <summary>The status for an installed and a latest version.</summary>
    public static string Of(string? installed, string? latest) => Versions.Compare(installed, latest) switch
    {
        VersionOrder.Newer or VersionOrder.Different => Available,
        _ => UpToDate
    };
}
