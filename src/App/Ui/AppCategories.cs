// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Ui;

/// <summary>The kinds of app, in one order, for the Category help (Apps page) and the Add an app dialog, so both list the same ones.</summary>
internal static class AppCategories
{
    public static readonly string[] Order = ["agent", "chat", "custom", "editor", "orchestrator", "runtime", "shared"];   // A to Z, like the Category menu on the Apps page

    /// <summary>One short line about a category.</summary>
    public static string About(string category) => category switch
    {
        "agent" => T.Get("category.agent.about"),
        "editor" => T.Get("category.editor.about"),
        "chat" => T.Get("category.chat.about"),
        "orchestrator" => T.Get("category.orchestrator.about"),
        "runtime" => T.Get("category.runtime.about"),
        "shared" => T.Get("category.shared.about"),
        "custom" => T.Get("category.custom.about"),
        _ => ""
    };

    /// <summary>One app's category: "Agent", "Editor".</summary>
    public static string One(string category) => category switch
    {
        "agent" => T.Get("category.agent.one"),
        "editor" => T.Get("category.editor.one"),
        "chat" => T.Get("category.chat.one"),
        "orchestrator" => T.Get("category.orchestrator.one"),
        "runtime" => T.Get("category.runtime.one"),
        "shared" => T.Get("category.shared.one"),
        "custom" => T.Get("category.custom.one"),
        _ => AppsView.Cap(category)
    };

    /// <summary>A category as a filter value: "Agents", "Editors".</summary>
    public static string Plural(string category) => category switch
    {
        "agent" => T.Get("category.agent.many"),
        "editor" => T.Get("category.editor.many"),
        "chat" => T.Get("category.chat.many"),
        "orchestrator" => T.Get("category.orchestrator.many"),
        "runtime" => T.Get("category.runtime.many"),
        "shared" => T.Get("category.shared.many"),
        "custom" => T.Get("category.custom.many"),
        _ => AppsView.Cap(category) + "s"   // a category written by hand in apps.json
    };
}
