// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;
using AiStackprint.Ui;

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;

using Xunit;

namespace AiStackprint.App.Tests;

/// <summary>Keys and sign-in: the Permissions tab and the card on an app's page, on a made-up environment and home (never the real ones).</summary>
public sealed class KeysTableTests : IDisposable
{
    private const string Sentinel = "sk-TESTVALUE-123";
    private readonly string _home = Path.Combine(Path.GetTempPath(), "sp-keys-ui-" + Guid.NewGuid().ToString("N"));

    public KeysTableTests()
    {
        Directory.CreateDirectory(Path.Combine(_home, ".claude"));
        File.WriteAllText(Path.Combine(_home, ".claude", ".credentials.json"), "{}");
        File.WriteAllText(Path.Combine(_home, ".bashrc"), "export ANTHROPIC_API_KEY=" + Sentinel + "\n");
    }

    public void Dispose() => Directory.Delete(_home, true);

    private (Window Window, Ctx Ctx, Func<string?> Went) Host()
    {
        var defs = AppCatalog.BuiltIn().Where(a => a.Id is "claude-code" or "goose").ToList();
        var s = new AppState
        {
            Defs = defs,
            Apps = [.. defs.Select(d => new AppInfo(d.Id, d.Name, d.Category, null, true, null))]
        };
        var w = new Window { Width = 1200, Height = 800 };
        string? went = null;
        var x = new Ctx(s, w, v => went = v, () => { })
        {
            Limits = new LimitsService(() => s.Settings),
            Keys = () => new KeyScan(_home, (n, t) => n == "ANTHROPIC_API_KEY" && t == EnvironmentVariableTarget.Process, OperatingSystem.IsWindows())
        };
        w.Show();
        return (w, x, () => went);
    }

    [AvaloniaFact]
    public void The_permissions_tab_lists_where_each_app_signs_in_and_never_a_value()
    {
        var (w, x, _) = Host();
        var view = new PermissionsView(x);
        w.Content = view.Build();
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        Assert.DoesNotContain("Claude subscription", Ui.Texts(w));   // Rules is open; keys are read only when their tab opens
        w.GetVisualDescendants().OfType<TabControl>().Single().SelectedIndex = 1;
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();

        var texts = Ui.Texts(w);
        Assert.Contains("Claude subscription", texts);
        Assert.Contains("Set twice", texts);   // a variable and an export line in .bashrc
        Assert.Contains(texts, t => t.StartsWith("Shell profile · line 1", StringComparison.Ordinal));
        Assert.Contains("Not read", texts);    // Goose keeps its keys in the system keyring
        Assert.DoesNotContain(texts, t => t.Contains(Sentinel, StringComparison.Ordinal));
        w.Close();
    }

    [AvaloniaFact]
    public void An_app_page_has_its_keys_card_with_the_documented_word_on_which_one_is_used()
    {
        var (w, x, _) = Host();
        w.Content = new AppDetailView(x).Build("claude-code");
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        Assert.Contains("Keys and sign-in", Ui.Texts(w));
        Assert.Contains(Ui.Texts(w), t => t.Contains("instead of the subscription", StringComparison.Ordinal));
        w.Close();
    }
}
