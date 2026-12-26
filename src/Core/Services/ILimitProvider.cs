// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>Reads one app's saved sign-in and asks its provider for limits. To support a new app: add a class and list it in <see cref="LimitProviders.All"/>.</summary>
public interface ILimitProvider
{
    string Id { get; }
    /// <summary>The only host this provider calls.</summary>
    string Host { get; }
    /// <summary>What a request holds, as Settings › Network says it.</summary>
    Phrase Sends => Phrase.Of("network.sends.signIn");
    Credential? Credential(string home);
    /// <summary>The environment variable that moves the app's sign-in to another folder; null when the app can show only one account.</summary>
    string? FolderVariable => null;
    /// <summary>The sign-in kept in another account's folder.</summary>
    Credential? CredentialIn(string folder) => null;
    /// <summary>Where the sign-in shown without a folder is kept.</summary>
    string OwnFolder(string home) => home;
    Task<LimitSnapshot> Fetch(HttpClient http, Credential c, CancellationToken ct);
    /// <summary>Limits the app wrote in its own logs (no network); null when it writes none.</summary>
    LimitSnapshot? FromLogs(AppDefinition d, IReadOnlyList<string> projects) => null;
    /// <summary>Every reading the app wrote in its own logs, for the pace chart (no network); empty when it writes none.</summary>
    IReadOnlyList<LimitReading> HistoryFromLogs(AppDefinition d, IReadOnlyList<string> projects) => [];
    /// <summary>
    /// The limit resets the app has not used (read only; never redeems one), asked from <see cref="Host"/> after each refresh; null when the provider has none.
    /// A provider that does says so in <see cref="AlsoAsks"/>, which the consent dialog repeats.
    /// </summary>
    Task<IReadOnlyList<LimitReset>?> Resets(HttpClient http, Credential c, CancellationToken ct) => Task.FromResult<IReadOnlyList<LimitReset>?>(null);
    Phrase? AlsoAsks => null;
    /// <summary>The app's own sign-in command (program first, fixed arguments), run in a terminal after the user confirms; null when the app has none to run from here.</summary>
    IReadOnlyList<string>? SignIn => null;
}
