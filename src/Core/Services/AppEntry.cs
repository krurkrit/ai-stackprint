// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>One row of the Add app dialog: an item of one of the app's lists in apps.json.</summary>
/// <param name="List">skills, configs, commands, agents or logs: the apps.json list it goes in.</param>
/// <param name="Path">As written in apps.json (~ for the home folder; Project and Local paths relative to a project folder).</param>
/// <param name="Level">System, Local, Project or User.</param>
/// <param name="Kind">configs only: instructions, settings, mcp, ignore or hooks.</param>
public sealed record AppEntry(string List, string Path, string Level, string Kind = "");
