// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>
/// Updates an app through its own command, only after the user confirmed a dialog that showed it. The command comes from the app's definition (apps.json), never from the saved
/// check result: the app's own <c>update.command</c>, else <c>npm install -g package@latest</c> for an app that was found as a global npm package. No shell is involved.
/// </summary>
public static class UpdateManager
{
    /// <summary>The command that updates this app, or null when there is none (an app with its own updater, or installed some way AI Stackprint does not drive).</summary>
    public static List<string>? Command(AppDefinition d, UpdateItem item)
    {
        var u = d.Update;
        if (u == null)
        {
            return null;
        }

        if (u.Command.Count > 0)
        {
            return u.Command.All(a => a.Length > 0) && NpmUpdates.PackageName().IsMatch(u.Command[0]) ? [.. u.Command] : null;
        }

        return item.Via == "npm" && u.Npm is { } package && NpmUpdates.PackageName().IsMatch(package) ? ["npm", "install", "-g", package + "@latest"] : null;
    }

    /// <summary>The command that updates a plugin through its app's own CLI (<c>pluginCommands.update</c>), or null when the app has none. The id is checked like an install's.</summary>
    public static List<string>? PluginCommand(AppDefinition d, string pluginId) =>
        d.PluginCommands is { Update.Count: > 0 } c ? PluginManager.Build(c.Update, pluginId, "user") : null;

    /// <summary>The command as shown in the confirm dialog.</summary>
    public static string Show(IReadOnlyList<string> command) => string.Join(' ', command);

    /// <summary>Runs <paramref name="command"/> (found on PATH) and returns its exit code and output.</summary>
    public static Task<(int Code, string Output)> Run(IReadOnlyList<string> command) => PluginManager.Run([.. command], null);
}
