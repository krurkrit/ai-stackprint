// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// Skills, Plugins, Commands or Agents page (the item kind: "Skill", "Plugin", "Command", "Agent"; commands and agents standalone or from a plugin):
/// the full list with filters, and the page of a clicked row. One instance per page, so each keeps its own state.
/// </summary>
internal class LibraryView(Ctx x, string kind)
{
    private readonly ItemBrowser _browser = new(x, kind, uses: true);

    public void Leave() => _browser.Leave();
    public void Filter(string? app, string? query, string? level = null) => _browser.Filter(app, query, level);

    /// <summary>Shows only the rows with a newer version (the Dashboard's Updates card).</summary>
    public void OnlyUpdates() => _browser.OnlyUpdates();

    public static bool Holds(string kind, Item i) => i.Kind == kind;

    /// <summary>The page title of a kind: Skills, Plugins, Commands, Agents.</summary>
    public static string Title(string kind) => T.Get(kind switch
    {
        "Plugin" => "library.plugins.title",
        "Skill" => "library.skills.title",
        "Command" => "library.commands.title",
        _ => "library.agents.title"
    });

    /// <summary>The page ⓘ: what the kind is and what the page may change.</summary>
    private static (string Head, string Body)[] About(string kind) => kind switch
    {
        "Plugin" =>
        [
            (T.Get("library.plugins.title"), T.Get("library.plugins.about.text")),
            (T.Get("library.about.changes"), T.Get("library.plugins.about.changes"))
        ],
        "Skill" =>
        [
            (T.Get("library.skills.title"), T.Get("library.skills.about.text")),
            (T.Get("library.about.changes"), T.Get("library.skills.about.changes"))
        ],
        "Command" =>
        [
            (T.Get("library.commands.title"), T.Get("library.commands.about.text")),
            (T.Get("library.about.changes"), T.Get("library.commands.about.changes"))
        ],
        _ =>
        [
            (T.Get("library.agents.title"), T.Get("library.agents.about.text")),
            (T.Get("library.about.changes"), T.Get("library.agents.about.changes"))
        ]
    };

    public Control Build()
    {
        var head = Head();
        var all = x.S.Items.Where(i => Holds(kind, i)).ToList();
        Control? right = kind switch
        {
            "Skill" => Btn(T.Get("library.addSkill"), () => AppActions.AddSkillPickApp(x, null), true, "add"),
            "Plugin" when x.S.Defs.Any(d => d.PluginCommands != null) => Btn(T.Get("library.addPlugin"), () => AppActions.AddPluginPickApp(x), true, "add"),
            _ => null   // commands and agents are added in the apps themselves
        };
        if (right != null)
        {
            DockPanel.SetDock(right, Dock.Right);
            head.Children.Add(right);
        }
        head.Children.Add(PageIntro.Titled(Title(kind), T.Get(kind switch
        {
            "Plugin" => "library.plugins.about",
            "Skill" => "library.skills.about",
            "Command" => "library.commands.about",
            _ => "library.agents.about"
        }), About(kind)));
        return _browser.Build([head], all, kind);
    }
}
