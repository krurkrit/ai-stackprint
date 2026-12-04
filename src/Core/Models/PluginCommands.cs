// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Models;

public class PluginCommands
{
    public List<string> Install { get; set; } = [];
    public List<string> Remove { get; set; } = [];
    public List<string> Update { get; set; } = [];   // {plugin}: the plugin's own update command
}
