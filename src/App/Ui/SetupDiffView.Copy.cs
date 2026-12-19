// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia.Controls;
using Avalonia.Media;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// A skill or instruction file the clicked app lacks: one button copies the shown version to the app's own place, after a confirm that lists what is
/// created (<see cref="SkillManager.Install"/>, <see cref="SetupSync.Create"/>). Nothing is replaced.
/// </summary>
internal sealed partial class SetupDiffView
{
    private const int Listed = 15;   // files named in the confirm; a dialog does not scroll
    private string? _copied;   // what to say after a copy

    private Control? CopyOffer(SetupRow row)
    {
        var version = _left >= 0 ? _left : _right;
        if (row.Kind == SetupCompare.Servers || _app == null || version < 0 || !row.Cells.TryGetValue(_app, out var cell) || cell.State != SyncCell.Missing
            || x.S.Def(_app) is not { } def)
        {
            return null;
        }

        var skill = row.Kind == SetupCompare.Skills;
        var source = row.Versions[version].Path;
        var app = x.AppName(_app);
        var dest = skill
            ? SkillManager.TargetRoot(def, "User", null) is { } root ? Path.Combine(root, Path.GetFileName(source.TrimEnd('/', '\\'))) : null
            : SetupSync.InstructionsFile(def);
        var why = dest == null ? app + (skill ? " has no skills folder to copy to." : " has no instruction file to copy to.")
            : Directory.Exists(dest) || File.Exists(dest) ? dest + " is already there, so it is left alone."
            : null;
        var button = Btn("Copy to " + app, () => Fire.Forget(skill ? CopySkillAsync(row.Name, app, def, source, dest!) : CopyInstructionsAsync(app, source, dest!, Sharing(def.Id, dest!))), true);
        button.IsEnabled = why == null;
        return Offer(app + (skill ? " does not have this skill." : " has no instruction file."), why ?? $"Copy version {(char)('A' + version)} to {dest}", button);
    }

    private Control Copied() => Offer("Copied.", _copied!, Btn("Back to Agents sync", () => x.Go("Setup")));

    private static Control Offer(string title, string text, params Control[] buttons) => Card(new StackPanel
    {
        Spacing = Space.M,
        Children = { Txt(title, TextSize.Small, true), Txt(text, TextSize.Small, false, Muted).With(t => t.TextWrapping = TextWrapping.Wrap), Row(buttons) }
    });

    private Task CopySkillAsync(string name, string app, AppDefinition def, string source, string dest) => CopyAsync($"Copy {name} to {app}?", () =>
    {
        var files = SkillManager.Files(source);
        var more = files.Count > Listed ? $"\nand {files.Count - Listed} more" : "";
        var others = def.SharedSkills != null ? "\n\nThis is the Shared agents folder: other apps that read it get the skill too." : "";
        return $"A new folder is created with {files.Count} file{(files.Count == 1 ? "" : "s")}. Nothing is replaced.\n\n{dest}\n{string.Join("\n", files.Take(Listed).Select(f => "• " + f))}{more}{others}"
            + "\n\nA skill can contain scripts that the app may run. Copy only skills you trust.";
    }, () => SkillManager.Install(source, Path.GetDirectoryName(dest)!, new ChangeNote(app, name, "Copied from " + source), ChangeKind.Sync), dest + " · Settings › History can undo it.");

    /// <summary>The other installed apps that read the same instruction file: they get the new one too.</summary>
    private string[] Sharing(string app, string file) => [.. x.S.Defs.Where(d => d.Id != app && x.Info(d.Id)?.Installed == true && SetupSync.InstructionsFile(d) == file).Select(d => d.Name)];

    private Task CopyInstructionsAsync(string app, string source, string dest, string[] also) => CopyAsync($"Copy the instructions to {app}?", () =>
    {
        var imports = File.ReadLines(source).Any(l => l.TrimStart().StartsWith('@')) ? "\n\nLines such as @file are copied as they are; this app may not follow them." : "";
        var shared = also.Length > 0 ? $"\n\n{string.Join(", ", also)} read this file too." : "";
        return $"A new file is created. Nothing is replaced.\n\n{dest}\n\nFrom {source}{shared}{imports}";
    }, () => SetupSync.Create(source, dest, new ChangeNote(app, Path.GetFileName(dest), "Copied from " + source), DataFolder.Backups), dest + " · Settings › History can undo it.");

    private async Task CopyAsync(string title, Func<string> message, Action copy, string done)
    {
        try
        {
            if (!await Dialogs.Confirm(x.Owner, title, message(), "Copy"))
            {
                return;
            }

            copy();
            _copied = done;
            x.Rescan();
            x.Go("Setup:" + _key);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            await Dialogs.Message(x.Owner, "Not copied", e.Message);
        }
    }
}
