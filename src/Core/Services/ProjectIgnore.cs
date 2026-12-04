// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <param name="Hidden">Files in the project that the file's patterns hide from the app.</param>
public record ProjectIgnore(string File, IReadOnlyList<string> Apps, int Hidden, int Total);
