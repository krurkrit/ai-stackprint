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

public sealed class UpdateSettingsTests
{
    private static (Window W, AppState S) Open(Action<AppState>? setup = null)
    {
        var s = new AppState();
        setup?.Invoke(s);
        var w = Ui.Show(UpdateView.Settings(new Ctx(s, new Window(), _ => { }, () => { })));
        return (w, s);
    }

    [AvaloniaFact]
    public void The_apps_block_has_the_daily_switch_one_switch_per_host_and_says_nothing_was_checked_yet()
    {
        var (w, _) = Open();
        var texts = Ui.Texts(w);

        Assert.Contains(w.GetVisualDescendants().OfType<DockPanel>(), d => d.Children.OfType<ToggleSwitch>().Any() && Ui.Texts(d).Contains("Check apps, plugins and skills for newer versions once a day"));
        Assert.Contains(NpmUpdates.RegistryHost, texts);                       // the host the first source asks
        Assert.Contains(GitSkillUpdates.ApiHost, texts);                       // skills cloned from GitHub
        Assert.Contains(texts, t => t.StartsWith("Apps installed from npm", StringComparison.Ordinal));
        Assert.Contains("Not checked yet", texts);
        Assert.False(w.GetVisualDescendants().OfType<Button>().Last(b => Ui.Texts(b).Contains("Check now")).IsEnabled);   // the switch is off (the first is the release check)
        w.Close();
    }

    [AvaloniaFact]
    public void With_the_switch_on_and_a_host_allowed_it_shows_the_last_check_and_what_failed()
    {
        var (w, _) = Open(s =>
        {
            s.Settings.CheckItemUpdates = true;
            s.Settings.UpdateHosts = [NpmUpdates.RegistryHost];
            s.Updates = new(DateTime.UtcNow.AddMinutes(-5), new() { ["npm"] = new(DateTime.UtcNow.AddMinutes(-5), false, Phrase.Raw("Could not reach registry.npmjs.org: no route. The last result is kept."), [new("App", "p", "A", "a", "1.0", "1.1", UpdateStatus.Available)]) });
        });
        var texts = Ui.Texts(w);

        Assert.Contains(texts, t => t.StartsWith("Last check 5 min ago · 1 update", StringComparison.Ordinal));
        Assert.Contains(texts, t => t.StartsWith("npm: Could not reach registry.npmjs.org", StringComparison.Ordinal));
        Assert.Contains(w.GetVisualDescendants().OfType<ToggleSwitch>(), t => t.IsChecked == true && t.OnContent as string == "");   // the host is allowed
        w.Close();
    }
}
