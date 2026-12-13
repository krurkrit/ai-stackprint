// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;
using Avalonia.Media;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>A skill the clicked app lacks: one button copies the shown version into its skills folder (<see cref="SkillManager.Install"/>), after a confirm that lists the files.</summary>
internal sealed partial class SetupDiffView
{
    private const int Listed = 15;   // files named in the confirm; a dialog does not scroll
    private string? _copied;   // the folder just created

    private Control? CopyOffer(SetupRow row)
    {
        var version = _left >= 0 ? _left : _right;
        if (row.Kind != SetupCompare.Skills || _app == null || version < 0 || !row.Cells.TryGetValue(_app, out var cell) || cell.State != SyncCell.Missing
            || x.S.Def(_app) is not { } def)
        {
            return null;
        }

        var source = row.Versions[version].Path;
        var app = x.AppName(_app);
        var root = SkillManager.TargetRoot(def, "User", null);
        var dest = root == null ? null : Path.Combine(root, Path.GetFileName(source.TrimEnd('/', '\\')));
        var why = dest == null ? app + " has no skills folder to copy to."
            : Directory.Exists(dest) || File.Exists(dest) ? dest + " is already there, so it is left alone."
            : null;
        var button = Btn("Copy to " + app, () => Fire.Forget(CopyAsync(row.Name, app, source, dest!, def.SharedSkills != null)), true);
        button.IsEnabled = why == null;
        return Offer(app + " does not have this skill.", why ?? $"Copy version {(char)('A' + version)} to {dest}", button);
    }

    private Control Copied() => Offer("Copied.", $"{_copied} · undo with Remove on the Skills page (it moves to backups).", Btn("Back to Agents sync", () => x.Go("Setup")));

    private static Control Offer(string title, string text, Control button) => Card(new StackPanel
    {
        Spacing = Space.M,
        Children = { Txt(title, TextSize.Small, true), Txt(text, TextSize.Small, false, Muted).With(t => t.TextWrapping = TextWrapping.Wrap), Row(button) }
    });

    private async Task CopyAsync(string name, string app, string source, string dest, bool shared)
    {
        try
        {
            var files = SkillManager.Files(source);
            var others = shared ? "\n\nThis is the Shared agents folder: other apps that read it get the skill too." : "";
            if (!await Dialogs.Confirm(x.Owner, $"Copy {name} to {app}?",
                    $"A new folder is created with {files.Count} file{(files.Count == 1 ? "" : "s")}. Nothing is replaced.\n\n{dest}\n{string.Join("\n", files.Take(Listed).Select(f => "• " + f))}{(files.Count > Listed ? $"\nand {files.Count - Listed} more" : "")}{others}\n\nA skill can contain scripts that the app may run. Copy only skills you trust.", "Copy"))
            {
                return;
            }

            _copied = SkillManager.Install(source, Path.GetDirectoryName(dest)!);
            x.Rescan();
            x.Go("Setup:" + _key);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            await Dialogs.Message(x.Owner, "Not copied", e.Message);
        }
    }
}
