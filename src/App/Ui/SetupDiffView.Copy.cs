// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;
using Avalonia.Controls;
using Avalonia.Media;
using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// A skill or instruction file the clicked app lacks: its side is "New copy for the app", an editor that starts as the other side's text; Save creates it in
/// the app's own place after a confirm that lists what is created (<see cref="SkillManager.Install"/>, <see cref="SetupSync.Create"/>). Nothing is replaced.
/// </summary>
internal sealed partial class SetupDiffView
{
    private const int Listed = 15;   // files named in a confirm; a dialog does not scroll
    private string? _copied;   // what to say after a copy

    /// <summary>Where a new copy goes: the app, its place, the text it starts as (<paramref name="Source"/>: a skill's folder or a file) and why it cannot go there (null: it can).</summary>
    private sealed record NewCopyPlan(string App, AppDefinition Def, string Dest, string Source, bool Skill, string? Why);

    /// <summary>The clicked app when it has none of this item (an instruction file or a skill), else null.</summary>
    private string? NewApp() => _row is { } row && row.Kind != SetupCompare.Servers && _app != null && row.Cells.TryGetValue(_app, out var c) && c.State == SyncCell.Missing ? _app : null;

    private NewCopyPlan? NewCopy(SetupRow row)
    {
        var version = _left >= 0 ? _left : _right;
        if (NewApp() is not { } app || version < 0 || (_left >= 0 && _right >= 0) || x.S.Def(app) is not { } def)
        {
            return null;
        }

        var skill = row.Kind == SetupCompare.Skills;
        var source = row.Versions[version].Path;
        var dest = skill
            ? SkillManager.TargetRoot(def, "User", null) is { } root ? Path.Combine(root, Path.GetFileName(source.TrimEnd('/', '\\'))) : null
            : SetupSync.InstructionsFile(def);
        var why = dest == null ? x.AppName(app) + (skill ? " has no skills folder to copy to." : " has no instruction file to copy to.")
            : Directory.Exists(dest) || File.Exists(dest) ? dest + " is already there, so it is left alone."
            : null;
        return new(app, def, dest ?? "", source, skill, why);
    }

    private Control? NewCopyNote(SetupRow row)
    {
        if (NewCopy(row) is not { } n)
        {
            return null;
        }

        var app = x.AppName(n.App);
        var side = _left < 0 ? "left" : "right";   // the side of the new copy
        var letter = (char)('A' + (_left >= 0 ? _left : _right));
        var files = n.Skill && Directory.Exists(n.Source) ? $" with {SkillManager.Files(n.Source).Count} files" : "";
        return Offer(app + (n.Skill ? " does not have this skill." : " has no instruction file."),
            n.Why ?? $"Save on the {side} creates {n.Dest}{files}. Nothing is replaced, and version {letter} is not changed.");
    }

    private Control Copied() => Offer("Copied.", _copied!, Btn("Back to Agents sync", () => x.Go("Setup")));

    private static Control Offer(string title, string text, params Control[] buttons) => Card(new StackPanel
    {
        Spacing = Space.M,
        Children = { Txt(title, TextSize.Small, true), Txt(text, TextSize.Small, false, Muted).With(t => t.TextWrapping = TextWrapping.Wrap), Row(buttons) }
    });

    /// <summary>The other installed apps that read the same instruction file: they get the new one too.</summary>
    private string[] Sharing(string app, string file) => [.. x.S.Defs.Where(d => d.Id != app && x.Info(d.Id)?.Installed == true && SetupSync.InstructionsFile(d) == file).Select(d => d.Name)];
}
