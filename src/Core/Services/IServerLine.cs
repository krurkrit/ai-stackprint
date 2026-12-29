// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json;

namespace AiStackprint.Services;

/// <summary>The way to one server being tested: its program's input and output, or its address.</summary>
internal interface IServerLine : IAsyncDisposable
{
    /// <summary>Sends a request (JSON-RPC, with <paramref name="id"/> in it) and waits for its answer: the whole message.</summary>
    Task<JsonElement> Ask(int id, string message, CancellationToken ct);

    /// <summary>Sends a message that has no answer.</summary>
    Task Tell(string message, CancellationToken ct);
}
