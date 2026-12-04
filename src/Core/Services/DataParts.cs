// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>The parts of your data that can be exported and imported.</summary>
[Flags]
public enum DataParts
{
    None = 0,
    Settings = 1,
    Models = 2,
    Apps = 4,
    Projects = 8,
    Usage = 16,
    All = Settings | Models | Apps | Projects | Usage,
}
