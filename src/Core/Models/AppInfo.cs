// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Models;

public record AppInfo(string Id, string Name, string Category, string? Logo, bool Installed, string? Folder);
