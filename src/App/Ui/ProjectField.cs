// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Ui;

/// <summary>
/// The Project filter of a list (skills, plugins, commands, agents, servers, hooks): one check box per project folder and one for the rows that
/// belong to none (User and System levels). Every one is checked at first; unchecking a project hides its rows.
/// </summary>
internal static class ProjectField
{
    /// <summary>The value of a row in no project.</summary>
    public const string None = "\u0000none";

    public const string Label = "filter.project";

    public static string Value(string? project) => string.IsNullOrEmpty(project) ? None : project;

    /// <summary>A project's folder name; "No project" for the rest.</summary>
    public static string Name(string value) => value == None ? T.Get("filter.noProject") : Ctx.ProjectName(value);

    /// <summary>Projects A to Z as everywhere else (<see cref="Ctx.ByName"/>), then "No project".</summary>
    public static IEnumerable<string> Order(IEnumerable<string> values)
    {
        var list = values.ToList();
        return Ctx.ByName(list.Where(v => v != None)).Concat(list.Where(v => v == None));
    }

    /// <summary>Adds the field to <paramref name="bar"/>; <paramref name="off"/> holds the unchecked projects.</summary>
    public static void Add<T>(FilterBar<T> bar, HashSet<string> off, Func<T, string?> project) => bar.Add(Label, off, i => [Value(project(i))], Name, Order);
}
