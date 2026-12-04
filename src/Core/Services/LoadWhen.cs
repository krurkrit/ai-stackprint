// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>When an app puts a file into the model's context.</summary>
public enum LoadWhen { Always, Imported, OnDemand, Conditional, AgentDecides, Manual, Ignored }
