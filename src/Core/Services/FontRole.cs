// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>One font setting the app has: its label, which of family, size and weight it uses, and the limits the app allows. Limits live here, not in saved settings.</summary>
public sealed record FontRole(string Key, string Label, FontLimit Size, FontLimit Weight, bool Mono, string DefaultFamily, string Note, string Group = "");
