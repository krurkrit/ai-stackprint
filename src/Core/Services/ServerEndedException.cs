// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>The program of a server being tested ended before it answered; <see cref="Code"/> is null when it only closed its output.</summary>
internal sealed class ServerEndedException(int? code) : IOException
{
    public int? Code { get; } = code;
}
