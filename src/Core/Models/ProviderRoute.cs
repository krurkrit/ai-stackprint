// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

namespace AiStackprint.Models;

/// <summary>Where requests go, as shown on Models › Providers: <c>direct</c>, <c>through …</c> or a host on this computer (<see cref="Local"/>).</summary>
public sealed record ProviderRoute(Phrase Label, bool Local);
