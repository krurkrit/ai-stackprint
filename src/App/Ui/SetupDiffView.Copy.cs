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
        var why = dest == null ? skill ? T.Get("sync.noSkillsFolder", ("app", x.AppName(app))) : T.Get("sync.noFileToCopyTo", ("app", x.AppName(app)))
            : Directory.Exists(dest) || File.Exists(dest) ? T.Get("sync.alreadyThere", ("path", dest))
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
        var left = _left < 0;   // the side of the new copy
        int? files = n.Skill && Directory.Exists(n.Source) ? SkillManager.Files(n.Source).Count : null;
        var how = files is { } count
            ? left ? T.Get("sync.new.leftFiles", ("path", n.Dest), ("count", count)) : T.Get("sync.new.rightFiles", ("path", n.Dest), ("count", count))
            : left ? T.Get("sync.new.left", ("path", n.Dest)) : T.Get("sync.new.right", ("path", n.Dest));
        return Offer(n.Skill ? T.Get("sync.new.noSkill", ("app", app)) : T.Get("sync.new.noFile", ("app", app)), n.Why ?? how);
    }

    private Control Copied() => Offer(T.Get("sync.copied"), _copied!, Btn(T.Get("sync.back"), () => x.Go("Setup")));

    private static Control Offer(string title, string text, params Control[] buttons) => Card(new StackPanel
    {
        Spacing = Space.M,
        Children = { Txt(title, TextSize.Badge, true), Txt(text, TextSize.Description, false, Muted).With(t => t.TextWrapping = TextWrapping.Wrap), Row(buttons) }
    });

    /// <summary>The other installed apps that read the same instruction file: they get the new one too.</summary>
    private string[] Sharing(string app, string file) => [.. x.S.Defs.Where(d => d.Id != app && x.Info(d.Id)?.Installed == true && SetupSync.InstructionsFile(d) == file).Select(d => d.Name)];
}
