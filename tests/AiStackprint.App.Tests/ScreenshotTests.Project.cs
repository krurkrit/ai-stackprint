// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;
using System.Text.Json;

using AiStackprint.Models;
using AiStackprint.Services;
using AiStackprint.Ui;

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;

using Xunit;

namespace AiStackprint.App.Tests;

public sealed partial class ScreenshotTests
{
    private const string DemoSha = "4f1c9a2b7d3e5f60718293a4b5c6d7e8f9012345";

    /// <summary>A project with a repository and three weeks of made-up sessions on two models.</summary>
    private AppState ProjectState()
    {
        var s = State();
        var project = s.Projects[0];
        void Write(string rel, string text)
        {
            var path = Path.Combine(project, rel.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, text);
        }

        Write(".git/HEAD", "ref: refs/heads/main\n");
        Write(".git/refs/heads/main", DemoSha + "\n");
        Write(".git/config", "[remote \"origin\"]\n\turl = https://github.com/acme/demo-project.git\n[branch \"main\"]\n\tremote = origin\n\tmerge = refs/heads/main\n");
        Write(".git/logs/HEAD", $"{DemoSha} {DemoSha} A <a@b.c> {DateTimeOffset.Now.AddHours(-2).ToUnixTimeSeconds()} +0000\tcommit: feat: cart totals with tax per region\n");
        Write(".claude/worktrees/tax/.git", "gitdir: " + Path.Combine(project, ".git", "worktrees", "tax"));
        Write(".git/worktrees/tax/gitdir", Path.Combine(project, ".claude", "worktrees", "tax", ".git"));
        Write(".git/worktrees/tax/HEAD", "ref: refs/heads/claude/tax\n");
        Write(".git/worktrees/tax/commondir", "../..");

        var logs = Directory.CreateDirectory(Path.Combine(_tmp, "sessions")).FullName;
        for (var i = 0; i < 18; i++)
        {
            var start = DateTime.Now.AddDays(-i * 1.3).AddHours(-1);
            var path = Path.Combine(logs, $"{new Guid(i + 1, 0, 0, new byte[8])}.jsonl");
            File.WriteAllLines(path, Enumerable.Range(0, 5).Select(n => JsonSerializer.Serialize(new
            {
                type = "assistant",
                timestamp = start.AddMinutes(n * 9).ToUniversalTime().ToString("O", CultureInfo.InvariantCulture),
                effort = i % 7 == 6 ? null : i % 5 == 3 && n > 2 ? "max" : new[] { "medium", "high", "medium", "low", "xhigh" }[i % 5],
                cwd = i % 6 == 2 ? Path.Combine(project, ".claude", "worktrees", "tax") : project,
                message = new
                {
                    id = $"m{i}-{n}",
                    role = "assistant",
                    model = i % 3 == 1 ? "claude-sonnet-4-5" : "claude-opus-4-5",
                    content = new object[] { new { type = "text", text = "Done." } },
                    usage = new { input_tokens = 4000 + (i * 700), output_tokens = 2500 + (n * 400), cache_creation_input_tokens = 30000, cache_read_input_tokens = 400000 }
                }
            })));
            File.SetLastWriteTime(path, start.AddMinutes(36));
        }

        Write(".claude/settings.json", """{ "effortLevel": "high", "modelSettings": { "claude-opus-5-5": { "effortLevel": "medium" } } }""");
        s.Def("claude-code")!.Configs.Add(new ConfigFile { Path = ".claude/settings.json", Level = "Project", Kind = "settings" });
        s.Def("claude-code")!.Logs.Add(new LogSource { Path = logs, Pattern = "*.jsonl", Depth = 3, Format = "claude-session" });
        return s;
    }

    [AvaloniaFact]
    public void A_project_with_sessions()
    {
        Assert.SkipUnless(_out != null, "Set STACKPRINT_SHOTS to a folder to write screenshots.");
        using var home = new FakeHome();
        var s = ProjectState();
        ProjectMemoryTests.WriteNotes(home, s.Projects[0]);
        ProjectMemoryTests.WritePlans(home);
        File.AppendAllText(Path.Combine(_tmp, "sessions", $"{new Guid(1, 0, 0, new byte[8])}.jsonl"), """{"type":"user","slug":"calm-red-fox"}""" + "\n");
        foreach (var theme in _themes)
        {
            Style(theme);
            var w = Open(new ProjectView(Context(s), _ => { }, _ => { }).Build(s.Projects[0]), 1280, 1100);
            Shot(w, $"project-overview-{theme.ToLowerInvariant()}");
            w.Close();
            Tab("Sessions");
            Tab("Memory");
            Tab("Files");

            var twin = Directory.CreateDirectory(Path.Combine(_tmp, "landing-page")).FullName;
            if (!s.Projects.Contains(twin))
            {
                s.Projects.Add(twin);
            }

            w = Open(new ProjectsView(Context(s)).Build(), 1280, 600);
            Shot(w, $"projects-{theme.ToLowerInvariant()}");
            w.Close();

            FoundProject[] found =
            [
                new(@"C:\Work\billing-worker", ["claude-code", "codex-cli"], 14, DateTime.Now.AddDays(-2), false), new(@"C:\Work\landing-page", ["claude-code"], 6, DateTime.Now.AddDays(-8), false),
                new(@"D:\Archive\old-prototype", ["codex-cli"], 3, DateTime.Now.AddDays(-70), false), new(@"C:\Work\billing-worker\src", ["claude-code"], 2, DateTime.Now.AddDays(-4), true)
            ];
            var find = Dialogs.FindProjectsChoice(_ => [.. found], id => id == "claude-code" ? "Claude Code" : "Codex CLI", _ => { });
            find.Show();
            Settle();
            Ui.WaitUntil(() => Ui.Texts(find).Contains("landing-page"));
            find.GetVisualDescendants().OfType<CheckBox>().First().IsChecked = true;
            Settle();
            Shot(find, $"projects-find-{theme.ToLowerInvariant()}");
            find.Close();

            void Tab(string name)
            {
                s.State.ProjectTab = name;
                w = Open(new ProjectView(Context(s), _ => { }, _ => { }).Build(s.Projects[0]), 1280, 1100);
                Shot(w, $"project-{name.ToLowerInvariant()}-{theme.ToLowerInvariant()}");
                w.Close();
                s.State.ProjectTab = "Overview";
            }
        }
    }
}
