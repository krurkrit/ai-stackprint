// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <param name="Hidden">Files the patterns hide.</param>
/// <param name="Dead">Patterns that match no file or folder.</param>
public record IgnoreResult(int Hidden, List<string> Dead);
