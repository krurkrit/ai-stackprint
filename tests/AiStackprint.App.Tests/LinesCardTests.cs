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

/// <summary>Usage › Lines changed: the agent's edits in made-up logs, code only at first, the Kind menu adds the others.</summary>
public sealed class LinesCardTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("lines-ui-").FullName;

    public void Dispose() => Directory.Delete(_dir, true);

    /// <summary>A session with one reply and two edits: a code file (+2 −1) and a new README (+3).</summary>
    internal static string Session(DateTime at, string folder = "/work/shop", string? effort = null)
    {
        var time = at.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture);
        object Result(string id, object r) => new
        {
            type = "user",
            timestamp = time,
            cwd = folder,
            message = new { role = "user", content = new object[] { new { type = "tool_result", tool_use_id = id, content = "ok" } } },
            toolUseResult = r
        };
        return string.Join('\n',
            JsonSerializer.Serialize(new
            {
                type = "assistant",
                timestamp = time,
                effort,
                cwd = folder,
                message = new
                {
                    id = "m-" + at.Ticks,
                    role = "assistant",
                    model = "claude-sonnet-4-5",
                    content = new object[] { new { type = "text", text = "Done." } },
                    usage = new { input_tokens = 1000, output_tokens = 200 }
                }
            }),
            JsonSerializer.Serialize(Result("t1-" + at.Ticks, new { filePath = "/work/shop/src/orders.ts", structuredPatch = new object[] { new { oldStart = 1, oldLines = 1, newStart = 1, newLines = 2, lines = new[] { "-a", "+b", "+c" } } } })),
            JsonSerializer.Serialize(Result("t2-" + at.Ticks, new { type = "create", filePath = "/work/shop/README.md", content = "one\ntwo\nthree\n", structuredPatch = Array.Empty<object>() }))) + "\n";
    }

    [AvaloniaFact]
    public void The_usage_page_counts_code_lines_and_the_kind_menu_adds_docs()
    {
        File.WriteAllText(Path.Combine(_dir, "s1.jsonl"), Session(DateTime.Now.AddHours(-1)));
        var s = new AppState
        {
            Defs = [new AppDefinition { Id = "demo", Name = "Demo App", Logs = { new LogSource { Path = _dir, Pattern = "*.jsonl", Format = "claude-session" } } }],
            Apps = [new AppInfo("demo", "Demo App", "agent", null, true, null)]
        };
        var w = new Window { Width = 1200, Height = 1600 };
        UsageView? view = null;
        var x = new Ctx(s, w, _ => { }, () => w.Content = view!.Build()) { Limits = new LimitsService(() => s.Settings) };
        view = new UsageView(x);
        w.Content = view.Build();
        w.Show();
        Ui.WaitUntil(() => Ui.Texts(w).Contains("Lines changed"));

        var texts = Ui.Texts(w);
        Assert.Contains("+2", texts);   // code only: orders.ts
        Assert.Contains("−1", texts);
        Assert.Contains("shop", texts);
        Assert.Contains("Docs", texts);

        Ui.FilterOnly(w, "Kind", LineCount.Docs);
        Ui.WaitUntil(() => Ui.Texts(w).Contains("+3"));
        Assert.Contains("+3", Ui.Texts(w));   // README.md
    }

    private AppState Demo(string folder = "shop")
    {
        File.WriteAllText(Path.Combine(_dir, "s1.jsonl"), Session(DateTime.Now.AddHours(-1), Path.Combine(_dir, "projects", "shop", "src"), "xhigh"));   // started in a folder inside the project
        var project = Directory.CreateDirectory(Path.Combine(_dir, "projects", folder)).FullName;
        var def = new AppDefinition { Id = "demo", Name = "Demo App", Logs = { new LogSource { Path = _dir, Pattern = "*.jsonl", Format = "claude-session" } } };
        var s = new AppState { Defs = [def], Apps = [new AppInfo("demo", "Demo App", "agent", null, true, null)] };
        s.Projects.Add(project);
        s.ProjectApps[project] = ["demo"];
        return s;
    }

    [AvaloniaFact]
    public void A_projects_overview_shows_the_use_and_code_lines_of_the_sessions_started_in_it()
    {
        var s = Demo();
        var w = new Window { Width = 1200, Height = 1400 };
        var x = new Ctx(s, w, _ => { }, () => { }) { Limits = new LimitsService(() => s.Settings) };
        w.Content = new ProjectView(x, _ => { }, _ => { }).Build(s.Projects[0]);
        w.Show();
        Ui.WaitUntil(() => Ui.Texts(w).Contains("orders.ts"));

        var texts = Ui.Texts(w);
        Assert.Contains("Lines changed · 30 days", texts);
        Assert.Contains("+2", texts);
        Assert.Contains("−1", texts);
        Assert.DoesNotContain("README.md", texts);   // code files only on this card
        Assert.Contains("Usage · 30 days", texts);   // the same session on the Usage card
        Assert.Contains("1.2K", texts);
        Assert.Contains("1 of 30", texts);
        Ui.WaitUntil(() => Ui.Texts(w).Contains("Effort · 30 days"));
        Assert.Contains("Extra high", Ui.Texts(w));
        Assert.Contains("100%", Ui.Texts(w));

        var other = Demo("notes");   // the logs name "shop": nothing for this folder
        w.Content = new ProjectView(new Ctx(other, w, _ => { }, () => { }) { Limits = new LimitsService(() => other.Settings) }, _ => { }, _ => { }).Build(other.Projects[0]);
        Ui.WaitUntil(() => Ui.Texts(w).Any(t => t.StartsWith("No code edits", StringComparison.Ordinal)));
    }

    [AvaloniaFact]
    public void The_Sessions_tab_lists_the_projects_sessions_counts_them_searches_and_opens_one()
    {
        var s = Demo();
        s.State.ProjectTab = "Sessions";
        var w = new Window { Width = 1200, Height = 900 };
        (string, string)? opened = null;
        var x = new Ctx(s, w, _ => { }, () => { }) { Limits = new LimitsService(() => s.Settings), OpenSession = (app, path) => opened = (app, path) };
        var view = new ProjectView(x, _ => { }, _ => { });
        w.Content = view.Build(s.Projects[0]);
        w.Show();
        Ui.WaitUntil(() => Ui.Texts(w).Contains("1.2K") && Ui.Texts(w).Contains("Sessions · 1"));
        var name = DateTime.Now.AddHours(-1).ToString("MMM d HH:mm", CultureInfo.CurrentCulture);   // not named by its app: when it started
        var row = Ui.Texts(w).First(t => t.Contains(name[..^2], StringComparison.Ordinal));
        Assert.DoesNotContain("running", Ui.Texts(w));
        Assert.Contains("Extra high", Ui.Texts(w));   // the Effort column
        Assert.Contains(Ui.Texts(w), t => t.StartsWith("1 session · ", StringComparison.Ordinal));
        Ui.Click(w.GetVisualDescendants().OfType<Button>().Last(b => ToolTip.GetTip(b) as string == "Resume, copy or show this session"));
        Assert.Null(opened);   // the button opens its menu, not the session
        Ui.ClickText(w, row);
        Assert.Equal(("demo", Path.Combine(_dir, "s1.jsonl")), opened);

        w.GetVisualDescendants().OfType<TextBox>().First(t => t.PlaceholderText == "Search sessions").Text = "nothing like it";
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        w.Content = view.Build(s.Projects[0]);   // headless timers do not run, so it searches when the page is built again
        Ui.WaitUntil(() => Ui.Texts(w).Contains("No session matches."));
        w.Close();
    }

    [AvaloniaFact]
    public void The_log_viewer_header_shows_the_sessions_lines()
    {
        var path = Path.Combine(_dir, "s1.jsonl");
        File.WriteAllText(path, Session(DateTime.Now.AddHours(-1)));
        var info = new FileInfo(path);
        var file = new LogFile("demo", "Sessions", path, info.Length, info.LastWriteTime, null, "claude-session");
        var w = new Window { Width = 1200, Height = 900 };
        w.Content = new LogViewer(new Ctx(new AppState(), w, _ => { }, () => { })).Build(file, () => { });
        w.Show();
        Ui.WaitUntil(() => Ui.Texts(w).Contains("+5 −1 · 2 files"));   // orders.ts +2 −1 and README.md +3
    }
}
