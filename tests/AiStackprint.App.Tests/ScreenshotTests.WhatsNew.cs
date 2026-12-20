// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;
using AiStackprint.Ui;

using Avalonia.Controls;
using Avalonia.Headless.XUnit;

using Xunit;

namespace AiStackprint.App.Tests;

/// <summary>What's new: the card after an update and the dialog with the notes.</summary>
public sealed partial class ScreenshotTests
{
    [AvaloniaFact]
    public void Whats_new_screenshots()
    {
        Assert.SkipUnless(_out != null, "Set STACKPRINT_SHOTS to a folder to write screenshots.");
        foreach (var theme in _themes)
        {
            Style(theme);
            var s = new AppState { Settings = SettingsStore.Defaults() };
            s.State.LastRunVersion = "0.7.4";
            s.State.WhatsNew = new StoredNotes { Version = "0.8.0", Markdown = "## 0.8.0 (2026-12-20)\n\n### New\n- Alert me… on the limits card, and a needs sign-in alert event\n- Keys and sign-in shows where each app gets its credentials, never the value\n- Models › Providers shows which apps use which provider and model\n- History page lists what the app changed, with Restore\n- Your own tags on skills, plugins, servers and projects\n\n### Fixed\n- A collapsed side menu keeps its scroll bar clear of the icons\n- Projects are listed A to Z\n" };
            var host = new StackPanel { VerticalAlignment = Avalonia.Layout.VerticalAlignment.Bottom };
            var w = new Window { Width = 560, Height = 330, Content = host };
            Toast.Host = host;
            w.Show();
            UpdateView.AfterUpdate(new Ctx(s, w, _ => { }, () => { }), "0.8.0");
            Ui.WaitUntil(() => Ui.Texts(w).Contains("Installed from 0.7.4"));
            Shot(w, $"whatsnew-card-{theme.ToLowerInvariant()}");
            Toast.Host = null;
            w.Close();

            var owner = new Window { Width = 800, Height = 600 };
            owner.Show();
            _ = Dialogs.WhatsNew(owner, "0.8.0", ReleaseNotes.Parse(s.State.WhatsNew.Markdown), () => { });
            var dlg = owner.OwnedWindows.Single();
            Ui.WaitUntil(() => Ui.Texts(dlg).Contains("Fixed"));
            Shot(dlg, $"whatsnew-dialog-{theme.ToLowerInvariant()}");
            dlg.Close();
            owner.Close();
        }
    }
}
