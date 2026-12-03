// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

public sealed partial class LimitsService
{
    /// <summary>
    /// The provider's list of unused limit resets, asked once per refresh (the same host, the same sign-in). Any failure leaves <paramref name="last"/>:
    /// the usage reading never waits for or depends on it, and a bad answer never changes the limit state.
    /// </summary>
    internal static async Task<IReadOnlyList<LimitReset>?> ReadResets(ILimitProvider p, Credential c, IReadOnlyList<LimitReset>? last)
    {
        try
        {
            return await p.Resets(Http, c, CancellationToken.None).ConfigureAwait(false) ?? last;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException or FormatException or OverflowException or InvalidOperationException)
        {
            return last;
        }
    }
}
