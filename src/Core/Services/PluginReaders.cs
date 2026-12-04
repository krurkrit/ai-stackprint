// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

namespace AiStackprint.Services;

public static class PluginReaders
{
    private static readonly IPluginReader[] _all =
        [new ClaudePluginReader(), new CodexPluginReader(), new FolderPluginReader(), new VsCodeExtensionReader(), new OpenCodeFileReader(),
         new OpenCodeConfigReader(), new GooseExtensionReader(), new EnabledListReader()];

    public static IPluginReader? Find(string? format) => format == null ? null : _all.FirstOrDefault(r => r.Format == format);

    /// <summary>Reads user-level plugins of <paramref name="app"/> at <paramref name="path"/>.</summary>
    public static void Read(this IPluginReader r, string path, AppDefinition app, List<Item> rows) => r.Read(path, new PluginContext(app, "User", null, null), rows);
}
