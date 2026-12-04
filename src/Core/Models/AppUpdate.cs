// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Models;

/// <summary>Argument lists for the app's own plugin CLI. Tokens: {plugin}, {scope}. Run without a shell.</summary>
/// <summary>How an app is checked for a newer version: its npm package, where a native install keeps its versions, and the command that updates it.</summary>
public class AppUpdate
{
    public string? Npm { get; set; }                           // npm package name: the latest version comes from registry.npmjs.org; the installed one from the global package
    public string? Versions { get; set; }                      // folder with one entry per installed version (a native install); the newest name is the installed version
    public List<string> Command { get; set; } = [];            // the app's own update command (argv, run without a shell); empty: npm install -g <package>@latest, for a global npm package only
}
