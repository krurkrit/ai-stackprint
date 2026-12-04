// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

public record ClaudeSettingsInfo(List<ClaudeRule> Rules, List<ClaudeSetting> Settings)
{
    public bool Any => Rules.Count > 0 || Settings.Count > 0;
}
