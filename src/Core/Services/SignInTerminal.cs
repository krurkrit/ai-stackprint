// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Diagnostics;

namespace AiStackprint.Services;

/// <summary>
/// Runs an app's own sign-in command (<see cref="ILimitProvider.SignIn"/>) in a terminal window the user can see and close, so the app never handles the sign-in:
/// the command saves its own credentials file, which the app only reads. No shell parses user text: the program is found on PATH and the arguments are the provider's fixed ones.
/// </summary>
public static class SignInTerminal
{
    /// <summary>Opens the terminal and returns true; false when the program or a terminal is not found.</summary>
    public static bool Start(IReadOnlyList<string> command)
    {
        if (PluginManager.Which(command[0]) is not { } exe)
        {
            return false;
        }

        var info = Build(exe, command.Skip(1).ToList(), PathUtil.OsMatches("windows") ? "windows" : PathUtil.OsMatches("macos") ? "macos" : "linux");
        if (info == null)
        {
            return false;
        }

        try
        {
            PathUtil.Launcher(info);
            return true;
        }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            return false;
        }
    }

    /// <summary>The process that opens the terminal for <paramref name="os"/> (windows, macos or linux); null when the system has no terminal we know.</summary>
    internal static ProcessStartInfo? Build(string exe, IReadOnlyList<string> args, string os)
    {
        switch (os)
        {
            case "windows":
                // A console window of its own, left open (/k) so a message is read; the arguments are fixed, never user text
                return new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "cmd.exe")) { Arguments = $"/k \"\"{exe}\" {string.Join(' ', args)}\"", UseShellExecute = false };
            case "macos":
                var line = string.Join(' ', new[] { exe }.Concat(args).Select(a => "'" + a.Replace("'", @"'\''") + "'"));
                var script = $"tell application \"Terminal\" to do script \"{line.Replace("\\", "\\\\").Replace("\"", "\\\"")}\"";
                return new ProcessStartInfo("/usr/bin/osascript") { ArgumentList = { "-e", script, "-e", "tell application \"Terminal\" to activate" } };
            default:
                var term = new[] { "x-terminal-emulator", "gnome-terminal", "konsole", "xfce4-terminal", "xterm" }.FirstOrDefault(t => PluginManager.Which(t) != null);
                if (term == null)
                {
                    return null;
                }

                var info = new ProcessStartInfo(PluginManager.Which(term)!);
                info.ArgumentList.Add(term == "gnome-terminal" ? "--" : "-e");
                info.ArgumentList.Add(exe);
                foreach (var a in args)
                {
                    info.ArgumentList.Add(a);
                }

                return info;
        }
    }
}
