// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <param name="Since">When the scan compared against was taken, in local time; null on the first run.</param>
public record ScanChanges(List<Change> Changes, DateTime? Since);
