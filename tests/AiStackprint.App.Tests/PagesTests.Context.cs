// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Ui;

using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;

using Xunit;

namespace AiStackprint.App.Tests;

public sealed partial class PagesTests
{
    [AvaloniaFact]
    public void Instruction_files_over_the_limit_show_in_red_and_the_file_marks_the_part_past_it()
    {
        var codexHome = Path.Combine(Path.GetTempPath(), "aistack-codex-" + Guid.NewGuid().ToString("N"));
        Environment.SetEnvironmentVariable("CODEX_HOME", codexHome);   // no global AGENTS.md
        try
        {
            var s = State();
            s.Defs = [new AppDefinition { Id = "codex", Name = "Codex", Category = "agent", Context = "codex", Configs = { new ConfigFile { Path = "AGENTS.md", Level = "Project", Kind = "instructions" } } }];
            s.Apps = [new AppInfo("codex", "Codex", "agent", null, true, null)];
            File.WriteAllText(Path.Combine(s.Projects[0], "AGENTS.md"), string.Concat(Enumerable.Repeat(new string('a', 79) + "\n", 500)));   // 40,000 bytes in 500 lines
            var w = new Window { Width = 1200, Height = 800 };
            ContextSection? section = null;
            var x = new Ctx(s, w, _ => { }, () => { }) { Refresh = () => w.Content = section!.Build(s.Projects[0], s.Apps.Select(a => a.Id).ToHashSet()) };
            section = new ContextSection(x);
            w.Show();
            x.Refresh();
            Settle();
            Ui.WaitUntil(() => !Ui.Texts(w).Contains("Reading instruction files…"));
            Assert.Contains(Ui.Texts(w), t => t.Contains("40,000 of 32,768 bytes (122%)", StringComparison.Ordinal) && t.Contains("over the limit.", StringComparison.Ordinal));
            Assert.Contains("1 file at launch · 40,000 bytes · ≈10,000 tokens", Ui.Texts(w));   // the cut file at full size
            Assert.Contains("How Codex reads", Ui.Texts(w));   // the app's rules beside its files
            Assert.Contains("Priority", Ui.Texts(w));

            Ui.ClickText(w, "AGENTS.md");
            Settle();
            Assert.Contains("In red: past Codex's 32,768-byte limit, not loaded.", Ui.Texts(w));
            var code = w.GetVisualDescendants().OfType<CodeView>().Single();
            Assert.Equal(32_768, code.MarkedFrom);
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();   // the view's lines come with a frame
            Settle();
            Assert.InRange(code.CenterLine(), 400, 420);   // scrolled to the red part (line 410)
            if (Environment.GetEnvironmentVariable("STACKPRINT_SHOTS") is { Length: > 0 } shots)
            {
                Directory.CreateDirectory(shots);
                w.CaptureRenderedFrame()?.Save(Path.Combine(shots, "feature-context-over-limit.png"), new Avalonia.Media.Imaging.PngBitmapEncoderOptions());
            }
            w.Close();
            Settle();
        }
        finally
        {
            Environment.SetEnvironmentVariable("CODEX_HOME", null);
        }
    }
}
