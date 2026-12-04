// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <param name="Context">What each app loads in the project, as the context section shows it.</param>
public record ProjectCheck(List<(AppDefinition App, ContextReport Report)> Context, List<ProjectIssue> Issues, List<ProjectProgram> Programs, List<ProjectIgnore> Ignores);
