// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Models;

/// <summary>The folder an app keeps its sign-in, settings and sessions in, for apps that can use another one: a second account (<see cref="Services.LimitAccounts"/>).</summary>
public class AppHome
{
    public string Path { get; set; } = "";               // ~/.claude
    public string Variable { get; set; } = "";           // the environment variable that names another folder: CLAUDE_CONFIG_DIR
    public List<string> Files { get; set; } = [];   // files kept beside the folder that move into the other one: ~/.claude.json
}
