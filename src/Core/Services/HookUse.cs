// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>How often one hook ran and failed.</summary>
/// <param name="Unnamed">Runs on the same event the log gives no command for, while more than one hook is on that event: any of them may have run.</param>
public sealed record HookUse(UseHistory Runs, UseHistory Failed, IReadOnlyList<ItemUse> Unnamed)
{
    public static readonly HookUse Unknown = new(UseHistory.Unknown, UseHistory.Unknown, []);

    /// <summary>Its last failure whose log is still there: where the error can be read.</summary>
    public ItemUse? LastFailure => Failed.Uses.Where(u => u.Session != "").MaxBy(u => (u.Day, u.Id));

    /// <summary>There may be more runs from <paramref name="from"/> on than <see cref="Runs"/> has.</summary>
    public bool AtLeast(DateOnly from) => Unnamed.Any(u => u.Day >= from);

    /// <summary>Whether the count from <paramref name="from"/> on says something: not when every run that may be its own has no command.</summary>
    public bool KnownFrom(DateOnly from) => Runs.Known && (Runs.Count(from) > 0 || !AtLeast(from));

    /// <summary>Each run counted from <paramref name="from"/> on failed.</summary>
    public bool FailsEveryTime(DateOnly from) => Runs.Count(from) is > 0 and var n && Failed.Count(from) == n;
}
