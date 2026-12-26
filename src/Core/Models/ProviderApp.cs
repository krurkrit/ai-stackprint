// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

namespace AiStackprint.Models;

/// <summary>An app that uses a provider: how it signs in (Keys and sign-in labels) and its route (<c>direct</c>, <c>through Bedrock</c>, a host; null when not known).</summary>
public sealed record ProviderApp(string AppId, string AppName, IReadOnlyList<string> Hows, Phrase? Route);
