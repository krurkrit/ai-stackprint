// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Models;

/// <summary>Another sign-in of an app, kept in its own config folder: it is shown as an app of its own (<see cref="Services.LimitAccounts"/>).</summary>
/// <param name="Name">From the folder; part of the account's id, so it never changes.</param>
/// <param name="Usage">Its session logs are read (Usage, Logs, a project's sessions).</param>
/// <param name="Label">The name you gave it; null: <paramref name="Name"/>.</param>
public sealed record LimitAccount(string App, string Name, string Folder, bool Usage = true, string? Label = null)
{
    [System.Text.Json.Serialization.JsonIgnore] public string Shown => Label ?? Name;
}
