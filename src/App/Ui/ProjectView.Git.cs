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
        Busy.Into(host, T.Get("git.reading"), _ => GitDetails.Read(project), g => g == null
            ? Txt(T.Get("git.none"), TextSize.Description, false, Muted)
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
            Line(T.Get("git.repository"), Mono(g.Repo.Folder));
        }

        Line(T.Get("git.branch"), g.Repo.Branch is { } branch ? Txt(branch, TextSize.Description, true) : Txt(T.Get("git.branch.none"), TextSize.Description, false, Muted));
        if (g.Follows is { } follows)
        {
            Line(T.Get("git.follows"), Txt(follows, TextSize.Description));
        }

        if (g.Repo.Commit is { } commit)
        {
            var details = new List<Control> { Txt(g.Subject ?? GitRepo.Short(commit), TextSize.Description) };
            if (g.Subject != null || g.When != null)
            {
                details.Add(Txt(string.Join(" · ", new[] { g.Subject == null ? null : GitRepo.Short(commit), g.When is { } at ? TimeText.Of(at) : null }.OfType<string>()), TextSize.Description, false, Muted));
            }

            Line(T.Get("git.lastCommit"), [.. details]);
        }
        else
        {
            Line(T.Get("git.lastCommit"), Txt(T.Get("git.lastCommit.none"), TextSize.Description, false, Muted));
        }

        if (g.Repo.Shown is { } remote)
        {
            Line(T.Get("git.remote"), Txt(remote, TextSize.Description));
        }

        if (g.Worktrees.Count > 0)
        {
            Line(T.Get("git.worktrees"), [.. g.Worktrees.Select(w => Txt(Shown(w.Folder, g.Repo.Folder) + " · " + (w.Branch ?? T.Get("git.detached")), TextSize.Description))]);
        }

        body.Children.Add(Txt(T.Get("git.note"), TextSize.Description, false, Muted));
        return body;
    }

    /// <summary>A worktree inside the repository by its path there, another by its full path.</summary>
    private static string Shown(string folder, string repo) =>
        Path.GetRelativePath(repo, folder) is var inside && !inside.StartsWith("..", StringComparison.Ordinal) && !Path.IsPathRooted(inside) ? inside.Replace('\\', '/') : folder;
}
