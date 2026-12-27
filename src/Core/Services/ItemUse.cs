// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>
/// Something an agent used on one day, from a session log: a skill it loaded (<see cref="Skill"/>), a <c>/name</c> the user typed (<see cref="Command"/>: a skill or a command),
/// an agent it started (<see cref="Agent"/>), a server's tool it called (<see cref="Server"/>), or a hook that ran (<see cref="Hook"/>, and again as <see cref="HookFailed"/> when it failed).
/// Names and counts only. A row with no kind and a count of 0 says that the day was counted, so a day with no use is told from a day nobody looked at.
/// </summary>
/// <param name="Name">As the log has it: a plugin's skill is <c>plugin:skill</c>, a server's tool <c>server/tool</c>, a hook its event and command (<see cref="HookName"/>).</param>
/// <param name="Id">The call's id in the log, so a copied or continued session counts once; not kept in the archive.</param>
/// <param name="Session">The log file; not kept in the archive.</param>
/// <param name="Time">How long hook runs took (<see cref="Hook"/> only).</param>
public sealed record ItemUse(DateOnly Day, string Kind, string Name, string Project, int Count, string Id = "", string Session = "", UseTime? Time = null)
{
    public const string Skill = "skill", Command = "command", Agent = "agent", Server = "server", Hook = "hook", HookFailed = "hook-failed";

    private const char Sep = '\u001f';

    /// <summary>A hook's name: its event and its command, secret-looking parts hidden (as <see cref="Services.Hook.What"/>); no command when the log does not say which hook ran.</summary>
    public static string HookName(string ev, string command) => ev + Sep + command;

    /// <summary>The event and command of a <see cref="HookName"/>.</summary>
    public (string Event, string Command) HookParts => Name.Split(Sep) is [var ev, var command] ? (ev, command) : (Name, "");

    /// <summary>The row that says <paramref name="day"/> was counted.</summary>
    public static ItemUse Counted(DateOnly day) => new(day, "", "", "", 0);

    /// <summary>One row per day, kind, name and project, without ids and log files.</summary>
    public static List<ItemUse> Sum(IEnumerable<ItemUse> uses) =>
        [.. uses.GroupBy(u => (u.Day, u.Kind, u.Name, u.Project)).Select(g => new ItemUse(g.Key.Day, g.Key.Kind, g.Key.Name, g.Key.Project, g.Sum(u => u.Count), Time: UseTime.Sum(g.Select(u => u.Time))))];
}
