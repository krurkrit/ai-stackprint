// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

namespace AiStackprint.Ui;

internal static partial class LimitsView
{
    /// <summary>What the "Sign in" button does, shown on hover: the exact command, and that the app never handles the sign-in.</summary>
    private static string SignInTip(AppDefinition d, IReadOnlyList<string> command) =>
        T.Get("limits.signIn.tip", ("command", string.Join(' ', command)), ("app", d.Name));

    /// <summary>"Sign in": runs the app's own command in a terminal window. The app never sees the sign-in: the command saves its own file, which the card reads.</summary>
    public static void SignIn(Ctx x, AppDefinition d, IReadOnlyList<string> command)
    {
        if (!SignInTerminal.Start(command))
        {
            Fire.Forget(Dialogs.Message(x.Owner, T.Get("limits.signIn.title", ("app", d.Name)),
                T.Get("limits.signIn.notFound", ("command", command[0]), ("app", d.Name)), false, true));
        }
    }
}
