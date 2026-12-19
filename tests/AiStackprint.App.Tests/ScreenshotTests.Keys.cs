// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;
using AiStackprint.Ui;

using Avalonia.Headless.XUnit;

namespace AiStackprint.App.Tests;

/// <summary>The Keys and sign-in tab and an app's card, on a made-up home and environment.</summary>
public sealed partial class ScreenshotTests
{
    [AvaloniaFact]
    public void Keys_and_sign_in()
    {
        if (_out == null)
        {
            return;
        }

        void Put(string rel, string text)
        {
            var path = Path.Combine(_tmp, rel);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, text);
        }

        Put(".claude/.credentials.json", "{}");
        Put(".zshrc", "alias ll='ls -l'\nexport ANTHROPIC_API_KEY=sample\n");
        Put(".codex/auth.json", "{}");
        Put(".gemini/.env", "GEMINI_API_KEY=sample\n");
        var defs = AppCatalog.BuiltIn().Where(a => a.Id is "claude-code" or "codex-cli" or "gemini-cli" or "aider" or "goose" or "cursor").ToList();
        var s = new AppState
        {
            Defs = defs,
            Apps = [.. defs.Select(d => new AppInfo(d.Id, d.Name, d.Category, d.Logo, true, null))]
        };
        var x = new Ctx(s, new Avalonia.Controls.Window(), _ => { }, () => { })
        {
            Limits = new LimitsService(() => s.Settings),
            Keys = () => new KeyScan(_tmp, (n, t) => n == "ANTHROPIC_API_KEY" && t == EnvironmentVariableTarget.User, true)
        };
        foreach (var theme in _themes)
        {
            Style(theme);
            var view = new PermissionsView(x);
            view.ShowKeys();
            var w = Open(view.Build(), 1280, 900);
            Shot(w, $"page-keys-{theme.ToLowerInvariant()}");
            w.Close();
            w = Open(new AppDetailView(x).Build("claude-code"), 1280, 900);
            Shot(w, $"page-app-keys-{theme.ToLowerInvariant()}");
            w.Close();
        }
    }
}
