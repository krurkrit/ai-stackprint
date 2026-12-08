// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Models;

/// <summary>Another sign-in of an app, kept in its own config folder: it gets a limits card of its own (<see cref="Services.LimitAccounts"/>).</summary>
public sealed record LimitAccount(string App, string Name, string Folder);
