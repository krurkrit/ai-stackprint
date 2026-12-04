// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>How the latest version stands against the installed one.</summary>
public enum VersionOrder
{
    /// <summary>The latest is newer: an update is available.</summary>
    Newer,
    /// <summary>Both name the same version.</summary>
    Same,
    /// <summary>The installed one is newer than the latest the source knows (a pre-release, a local build).</summary>
    Older,
    /// <summary>They cannot be put in order (commit hashes, free text) and are not equal.</summary>
    Different
}
