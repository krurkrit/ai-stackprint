// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>The file cannot be imported (not an export, or from a newer AI Stackprint).</summary>
public sealed class ImportRefusedException(string message) : Exception(message);
