// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

namespace AiStackprint.Ui;

internal static partial class LimitsView
{
    /// <summary>"Sign in": a dialog shows the command, and after Open it runs in a terminal window. The app never sees the sign-in: the command saves its own file, which the card reads.</summary>
    public static void SignIn(Ctx x, AppDefinition d, IReadOnlyList<string> command) => Fire.Forget(SignInAsync(x, d, command));

    private static async Task SignInAsync(Ctx x, AppDefinition d, IReadOnlyList<string> command)
    {
        var ok = await Dialogs.Confirm(x.Owner, $"Sign in to {d.Name}",
            $"AI Stackprint will open a terminal and run {d.Name}'s own sign-in:\n\n{string.Join(' ', command)}\n\n" +
            $"{d.Name} saves the sign-in itself; AI Stackprint only reads that file, as before, and never sees your password. " +
            "Close the terminal when it says you are signed in; the card updates by itself.", "Open terminal and sign in").ConfigureAwait(true);
        if (ok && !SignInTerminal.Start(command))
        {
            await Dialogs.Message(x.Owner, $"Sign in to {d.Name}",
                $"The {command[0]} command or a terminal was not found on this computer, so AI Stackprint cannot start the sign-in. Install {d.Name}, or sign in from the app itself; this card picks it up by itself.", false, true).ConfigureAwait(true);
        }
    }
}
