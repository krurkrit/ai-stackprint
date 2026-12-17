// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

namespace AiStackprint.Ui;

internal static partial class LimitsView
{
    /// <summary>What the "Sign in" button does, shown on hover: the exact command, and that the app never handles the sign-in.</summary>
    private static string SignInTip(AppDefinition d, IReadOnlyList<string> command) =>
        $"Opens a terminal and runs: {string.Join(' ', command)}\n" +
        $"{d.Name} saves the sign-in itself; AI Stackprint never sees your password. The card updates by itself.";

    /// <summary>"Sign in": runs the app's own command in a terminal window. The app never sees the sign-in: the command saves its own file, which the card reads.</summary>
    public static void SignIn(Ctx x, AppDefinition d, IReadOnlyList<string> command)
    {
        if (!SignInTerminal.Start(command))
        {
            Fire.Forget(Dialogs.Message(x.Owner, $"Sign in to {d.Name}",
                $"The {command[0]} command or a terminal was not found on this computer, so AI Stackprint cannot start the sign-in. Install {d.Name}, or sign in from the app itself; this card picks it up by itself.", false, true));
        }
    }
}
