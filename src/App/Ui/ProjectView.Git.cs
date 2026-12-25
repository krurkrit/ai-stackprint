// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>Overview's Git card: branch, last commit, remote and worktrees, from the repository's files (<see cref="GitDetails"/>; git is never run).</summary>
internal partial class ProjectView
{
    private static Border Git(string project)
    {
        var host = new ContentControl();
        Busy.Into(host, "Reading the repository…", _ => GitDetails.Read(project), g => g == null
            ? Txt("This folder is not in a git repository.", TextSize.Description, false, Muted)
            : GitBody(project, g));
        return Section("branch", "Git", host);
    }

    private static StackPanel GitBody(string project, GitDetails g)
    {
        var body = new StackPanel { Spacing = Space.M };
        void Line(string label, params Control[] value)
        {
            var grid = new Grid { ColumnDefinitions = [new(Widths.LabelS, GridUnitType.Pixel), new(GridLength.Star)] };
            var stack = new StackPanel { Spacing = Space.XXS };
            stack.Children.AddRange(value);
            Grid.SetColumn(stack, 1);
            grid.Children.Add(Txt(label, TextSize.Description, false, Muted));
            grid.Children.Add(stack);
            body.Children.Add(grid);
        }

        if (!ProjectStore.Same(g.Repo.Folder, project))
        {
            Line("Repository", Mono(g.Repo.Folder));
        }

        Line("Branch", g.Repo.Branch is { } branch ? Txt(branch, TextSize.Description, true) : Txt("None (a detached HEAD)", TextSize.Description, false, Muted));
        if (g.Follows is { } follows)
        {
            Line("Follows", Txt(follows, TextSize.Description));
        }

        if (g.Repo.Commit is { } commit)
        {
            var details = new List<Control> { Txt(g.Subject ?? GitRepo.Short(commit), TextSize.Description) };
            if (g.Subject != null || g.When != null)
            {
                details.Add(Txt(string.Join(" · ", new[] { g.Subject == null ? null : GitRepo.Short(commit), g.When is { } at ? TimeText.Of(at) : null }.OfType<string>()), TextSize.Description, false, Muted));
            }

            Line("Last commit", [.. details]);
        }
        else
        {
            Line("Last commit", Txt("None yet", TextSize.Description, false, Muted));
        }

        if (g.Repo.Shown is { } remote)
        {
            Line("Remote", Txt(remote, TextSize.Description));
        }

        if (g.Worktrees.Count > 0)
        {
            Line("Worktrees", [.. g.Worktrees.Select(w => Txt($"{Shown(w.Folder, g.Repo.Folder)} · {w.Branch ?? "detached"}", TextSize.Description))]);
        }

        body.Children.Add(Txt("Read from the .git files; git is not run, so changed files are not counted.", TextSize.Description, false, Muted));
        return body;
    }

    /// <summary>A worktree inside the repository by its path there, another by its full path.</summary>
    private static string Shown(string folder, string repo) =>
        Path.GetRelativePath(repo, folder) is var inside && !inside.StartsWith("..", StringComparison.Ordinal) && !Path.IsPathRooted(inside) ? inside.Replace('\\', '/') : folder;
}
