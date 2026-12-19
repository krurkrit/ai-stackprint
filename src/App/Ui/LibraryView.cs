// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// Skills, Plugins, Commands or Agents page (the item kind: "Skill", "Plugin", "Command", "Agent"; commands and agents standalone or from a plugin):
/// the full list with filters and the bottom detail panel. One instance per page, so each keeps its own state.
/// </summary>
internal class LibraryView(Ctx x, string kind)
{
    private readonly ItemBrowser _browser = new(x, kind);

    public void Leave() => _browser.Leave();
    public void Select(Item i) => _browser.Select(i);
    public void Filter(string? app, string? query, string? level = null) => _browser.Filter(app, query, level);

    /// <summary>Shows only the rows with a newer version (the Dashboard's Updates card).</summary>
    public void OnlyUpdates() => _browser.OnlyUpdates();

    public static bool Holds(string kind, Item i) => i.Kind == kind;

    /// <summary>The page title of a kind: Skills, Plugins, Commands, Agents.</summary>
    public static string Title(string kind) => kind + "s";

    /// <summary>The page ⓘ: what the kind is and what the page may change.</summary>
    private static (string Head, string Body)[] About(string kind) => kind switch
    {
        "Plugin" =>
        [
            ("Plugins", "A plugin bundles skills, commands, agents, hooks and servers for one app."),
            ("Changes", "Adding or removing a plugin runs the app's own command, after you confirm it.")
        ],
        "Skill" =>
        [
            ("Skills", "A skill is a folder with a SKILL.md: the agent loads it when its description fits the task, or when you call it."),
            ("Changes", "A removed skill goes to the backups folder; nothing is deleted.")
        ],
        "Command" =>
        [
            ("Commands", "A slash command is a prompt saved in a file; it runs when you type its name."),
            ("Changes", "Read only: add and change commands in the apps themselves.")
        ],
        _ =>
        [
            ("Agents", "A sub-agent is a prompt and a tool list that an agent can hand a task to."),
            ("Changes", "Read only: add and change agents in the apps themselves.")
        ]
    };

    public Control Build()
    {
        var head = Head();
        var all = x.S.Items.Where(i => Holds(kind, i)).ToList();
        Control? right = kind switch
        {
            "Skill" => Btn("Add skill", () => AppActions.AddSkillPickApp(x, null), true, "add"),
            "Plugin" when x.S.Defs.Any(d => d.PluginCommands != null) => Btn("Add plugin", () => AppActions.AddPluginPickApp(x), true, "add"),
            _ => null   // commands and agents are added in the apps themselves
        };
        if (right != null)
        {
            DockPanel.SetDock(right, Dock.Right);
            head.Children.Add(right);
        }
        head.Children.Add(PageIntro.Titled(Title(kind), $"About {Title(kind).ToLowerInvariant()}", About(kind)));
        return _browser.Build([head], all);
    }
}
