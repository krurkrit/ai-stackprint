// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>One side of the comparison page: what it shows, whose copy it is, and where its text comes from.</summary>
internal sealed partial class SetupDiffView
{
    private sealed class Pane
    {
        public int Side, Version;
        public string? App;   // whose copy it is: edits are kept under it; null: nothing can be typed here
        public string File = "";
        public bool New, Editable, Editing;   // Editable: it can be typed in; Editing: it is an editor now (a new copy always is)
        public string Title = "", Base = "";   // Base: the text on disk (for a new copy: the other side's), as the diff reads it
        public string? Placeholder;   // shown instead of an editor (binary file, too big)
        public CodeView? View;
        public FilterMenu? Menu;   // which apps' files are written (a version several apps hold)
        public readonly List<(Button Button, int Line, bool ToRight)> Marks = [];
        public Button? Save, Discard, Done;
        public TextBlock Note = Txt("", TextSize.Caption, false, WarningKey);
    }

    /// <summary>"" for an instruction file; a skill's file name otherwise.</summary>
    private string ShownFile(SetupRow row) => row.Kind == SetupCompare.Skills ? _file ?? "SKILL.md" : "";

    private static (string Text, string? Placeholder) Read(SetupRow row, SetupVersion v, string file)
    {
        if (row.Kind == SetupCompare.Servers)
        {
            return (SetupDiff.Clean(SetupDiff.ServerText(v.Text)), null);
        }

        var rel = row.Kind == SetupCompare.Skills ? file : null;
        if (SetupDiff.IsBinary(v.Path, rel))
        {
            return ("", "Binary file: it is compared by content and copied as it is.");
        }

        var text = SetupDiff.Read(v.Path, rel);
        var path = Directory.Exists(v.Path) ? Path.Combine(v.Path, rel ?? "SKILL.md") : v.Path;
        return text == null && System.IO.File.Exists(path) ? ("", "Too big to show here.") : (SetupDiff.Clean(text), null);
    }

    private Pane MakePane(SetupRow row, int side)
    {
        var version = side == 0 ? _left : _right;
        var other = side == 0 ? _right : _left;
        var p = new Pane { Side = side, Version = version, File = ShownFile(row) };
        if (version >= 0)
        {
            var v = row.Versions[version];
            p.App = v.Apps[0];
            p.Title = $"{(char)('A' + version)} · {string.Join(", ", v.Apps.Select(x.AppName))}";
            (p.Base, p.Placeholder) = Read(row, v, p.File);
            p.Editable = row.Kind != SetupCompare.Servers && p.Placeholder == null && !(side == 1 && version == _left);   // the same version twice: only the left is typed in
        }
        else if (other >= 0 && NewCopy(row) is { Why: null } n)
        {
            p.App = n.App;
            p.New = true;
            p.Title = "New copy for " + x.AppName(n.App);
            (p.Base, p.Placeholder) = Read(row, row.Versions[other], p.File);
            p.Editable = p.Placeholder == null;
        }
        else
        {
            p.Title = Label(-1);
        }

        p.Editing = p.Editable && (p.New || _editing[side]);
        return p;
    }
}
