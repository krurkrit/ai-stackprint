// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>
/// Reads an app's installed plugins or extensions. To support a new format: add a class and list it in <see cref="PluginReaders"/>;
/// an app names it in its "plugins" list (<see cref="PluginSource"/>) or, for Claude Code, "pluginFormat".
/// </summary>
public interface IPluginReader
{
    string Format { get; }
    void Read(string path, PluginContext ctx, List<Item> rows);
}
