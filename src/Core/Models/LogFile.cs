// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Models;

public record LogFile(string App, string Label, string Path, long Size, DateTime Modified, string? Project, string? Format = null, string? Account = null);
