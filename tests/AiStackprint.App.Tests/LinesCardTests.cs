// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;
using System.Text.Json;

using AiStackprint.Models;
using AiStackprint.Services;
using AiStackprint.Ui;

using Avalonia.Controls;
using Avalonia.Headless.XUnit;

using Xunit;

namespace AiStackprint.App.Tests;

/// <summary>Usage › Lines changed: the agent's edits in made-up logs, code only at first, the Kind menu adds the others.</summary>
public sealed class LinesCardTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("lines-ui-").FullName;

    public void Dispose() => Directory.Delete(_dir, true);

    /// <summary>A session with one reply and two edits: a code file (+2 −1) and a new README (+3).</summary>
    internal static string Session(DateTime at)
    {
        var time = at.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture);
        object Result(string id, object r) => new
        {
            type = "user",
            timestamp = time,
            cwd = "/work/shop",
            message = new { role = "user", content = new object[] { new { type = "tool_result", tool_use_id = id, content = "ok" } } },
            toolUseResult = r
        };
        return string.Join('\n',
            JsonSerializer.Serialize(new
            {
                type = "assistant",
                timestamp = time,
                cwd = "/work/shop",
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
}
