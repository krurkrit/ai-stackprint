// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;
using AiStackprint.Ui;

using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;

using Xunit;

namespace AiStackprint.App.Tests;

/// <summary>The Usage card's Account drop-down: in the header, only with two or more accounts; picking one shows only its use.</summary>
public sealed class UsageCardAccountTests : IDisposable
{
    private static readonly string? _out = Environment.GetEnvironmentVariable("STACKPRINT_SHOTS");
    private readonly string _tmp = Directory.CreateTempSubdirectory("sp-accounts-").FullName;

    public void Dispose() => Directory.Delete(_tmp, true);

    private AppDefinition Def()
    {
        var when = DateTime.UtcNow.AddHours(-2).ToString("yyyy-MM-ddTHH:mm:ssZ");
        foreach (var (folder, n) in new[] { ("work", 1), ("home", 2) })
        {
            var dir = Path.Combine(_tmp, folder, "p");
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "s.jsonl"),
                "{\"type\":\"assistant\",\"timestamp\":\"" + when + "\",\"requestId\":\"r" + n + "\",\"message\":{\"id\":\"m" + n + "\",\"model\":\"claude-opus-5-5\",\"usage\":{\"input_tokens\":" + (n * 1000) + ",\"output_tokens\":10},\"content\":[]}}\n");
        }

        return new AppDefinition
        {
            Id = "claude-code",
            Name = "Claude Code",
            Category = "agent",
            Usage =
            [
                new() { Path = Path.Combine(_tmp, "work"), Pattern = "*.jsonl", Depth = 3, Label = "Sessions", Format = "claude-session", Account = "Work" },
                new() { Path = Path.Combine(_tmp, "home"), Pattern = "*.jsonl", Depth = 3, Label = "Sessions", Format = "claude-session", Account = "Personal" }
            ]
        };
    }

    [AvaloniaFact]
    public void Two_accounts_get_a_drop_down_in_the_header_that_filters_the_card()
    {
        var d = Def();
        var s = new AppState { Defs = [d], Apps = [new AppInfo(d.Id, d.Name, d.Category, null, true, null)] };
        var w = new Window { Width = 1100, Height = 700 };
        var x = new Ctx(s, w, _ => { }, () => { }) { Limits = new LimitsService(() => s.Settings) };
        w.Content = new UsageCard(x, d, new UsageCard.Prefs()).Build();
        w.Show();
        Ui.WaitUntil(() => w.GetVisualDescendants().OfType<ComboBox>().Any(), 15000);

        var pick = w.GetVisualDescendants().OfType<ComboBox>().Single();
        Assert.Equal(["All accounts", "Personal", "Work"], pick.ItemsSource!.Cast<string>());
        Assert.Equal(0, pick.SelectedIndex);
        Assert.Contains("3K", Ui.Texts(w));   // both accounts: 1K + 2K input

        if (_out != null)
        {
            foreach (var theme in new[] { "Light", "Dark" })
            {
                var st = SettingsStore.Defaults();
                st.Theme = theme;
                Theme.Appearance(Avalonia.Application.Current!, st);
                Avalonia.Threading.Dispatcher.UIThread.RunJobs();
                Directory.CreateDirectory(_out);
#pragma warning disable CS0618 // Save(path) writes a PNG
                w.CaptureRenderedFrame()!.Save(Path.Combine(_out, $"usage-account-{theme.ToLowerInvariant()}.png"));
#pragma warning restore CS0618
            }

            Theme.Appearance(Avalonia.Application.Current!, SettingsStore.Defaults());
        }

        pick.SelectedIndex = 2;   // Work
        Ui.WaitUntil(() => Ui.Texts(w).Contains("1K"), 15000);
        w.Close();
    }
}
