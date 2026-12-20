// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

namespace AiStackprint.Ui;

/// <summary>Save and Discard of a side, and the question when the page is left with typed text: what is written is confirmed first, and each old file is copied to the backups folder.</summary>
internal sealed partial class SetupDiffView
{
    /// <summary>Some side has text typed that is not saved: leaving the page loses it.</summary>
    public bool HasEdits => _edits.Count > 0;

    /// <summary>True when the page may be left: it has no typed text, or the user chose to discard it.</summary>
    public async Task<bool> AskLeaveAsync()
    {
        if (!HasEdits)
        {
            return true;
        }

        if (!await Dialogs.Confirm(x.Owner, "Discard your edits?", "Text you typed on the Agents sync page is not saved yet. Leaving the page loses it.", "Discard", true))
        {
            return false;
        }

        _edits.Clear();
        return true;
    }

    private void Discard(Pane p)
    {
        if (p.App == null)
        {
            return;
        }

        foreach (var key in _edits.Keys.Where(k => k.App == p.App).ToList())
        {
            _edits.Remove(key);
        }

        if (!p.New)
        {
            _editing[p.Side] = false;   // Discard also ends editing the side: the lined-up view is back with the text on disk
        }

        Relayout();
    }

    private void StartEdit(Pane p)
    {
        _editing[p.Side] = true;
        Relayout();
    }

    /// <summary>Ends editing a side: the rows are lined up again, with the typed text in them (nothing is written).</summary>
    private void Done(Pane p)
    {
        _editing[p.Side] = false;
        Relayout();
    }

    /// <summary>The files a side's text is written to: one per app that holds that version; each typed file of a skill.</summary>
    private List<SetupWrite> Targets(Pane p)
    {
        var writes = new List<SetupWrite>();
        foreach (var ((_, file), text) in _edits.Where(e => e.Key.App == p.App))
        {
            foreach (var holder in _row!.Versions[p.Version].Apps.Where(a => !_skip[p.Side].Contains(a)))
            {
                var path = _row.Cells[holder].Path;
                var target = path != null && Directory.Exists(path) ? Path.Combine(path, file.Length > 0 ? file : "SKILL.md") : path;
                if (target != null)
                {
                    var old = File.Exists(target) ? File.ReadAllText(target) : null;
                    writes.Add(new SetupWrite(target, SetupSync.Restyle(text, old), old));
                }
            }
        }

        return [.. writes.DistinctBy(w => w.File)];   // two apps can read one shared folder
    }

    private async Task SaveAsync(Pane[] panes)
    {
        if (_row == null || panes.Length == 0 || panes.Any(p => p.App == null))
        {
            return;
        }

        if (panes[0].New)
        {
            await CreateAsync();
            return;
        }

        var writes = panes.SelectMany(Targets).DistinctBy(w => w.File).ToList();
        if (writes.Count == 0)
        {
            return;
        }

        var apps = panes.SelectMany(p => _row.Versions[p.Version].Apps.Where(a => !_skip[p.Side].Contains(a))).Distinct().Select(x.AppName);
        var what = _row.Kind == SetupCompare.Skills ? "Skill files · changes saved" : "Instruction file · changes saved";
        var list = string.Join("\n", writes.Take(Listed).Select(w => "• " + w.File)) + (writes.Count > Listed ? $"\nand {writes.Count - Listed} more" : "");
        if (!await Dialogs.Confirm(x.Owner, "Save the changes?", $"These files are replaced:\n{list}\n\nEach old file is copied to the backups folder first; Settings › History puts them back.", "Save"))
        {
            return;
        }

        try
        {
            var backup = SetupSync.Write(writes, DataFolder.Backups, null, string.Join(", ", apps), _row.Name, what);
            _edits.Clear();
            ResetSides();
            await Dialogs.Message(x.Owner, "Saved", $"The old files are in {backup}.");
            _left = int.MinValue;
            x.Rescan();
            x.Go("Setup:" + _key);
        }
        catch (IOException e)
        {
            await Dialogs.Message(x.Owner, "Not saved", e.Message);
        }
    }

    /// <summary>Creates the new copy: the other side's skill folder (or file) with the text typed here, in the app's own place.</summary>
    private async Task CreateAsync()
    {
        if (NewCopy(_row!) is not { Why: null } n)
        {
            return;
        }

        var typed = _edits.Where(e => e.Key.App == n.App).ToDictionary(e => e.Key.File, e => e.Value);
        var yours = typed.Count == 0 ? "copied as it is" : $"{typed.Count} file{(typed.Count == 1 ? "" : "s")} with your text";
        var files = n.Skill ? SkillManager.Files(n.Source) : [Path.GetFileName(n.Dest)];
        var list = string.Join("\n", files.Take(Listed).Select(f => $"• {f}" + (typed.ContainsKey(n.Skill ? f : "") ? " (your text)" : "")));
        var more = files.Count > Listed ? $"\nand {files.Count - Listed} more" : "";
        var others = n.Skill ? (n.Def.SharedSkills != null ? "\n\nThis is the Shared agents folder: other apps that read it get the skill too." : "")
            : Sharing(n.Def.Id, n.Dest) is { Length: > 0 } also ? $"\n\n{string.Join(", ", also)} read this file too." : "";
        var message = $"{(n.Skill ? "A new folder is created" : "A new file is created")}: {yours}. Nothing is replaced.\n\n{n.Dest}\n{list}{more}{others}"
            + (n.Skill ? "\n\nA skill can contain scripts that the app may run. Copy only skills you trust." : "");
        if (!await Dialogs.Confirm(x.Owner, "Create the new copy?", message, "Create"))
        {
            return;
        }

        var stage = Directory.CreateTempSubdirectory("stackprint-copy-").FullName;
        try
        {
            var note = new ChangeNote(n.App, _row!.Name, "Copied from " + n.Source + (typed.Count > 0 ? ", edited" : ""));
            if (n.Skill)
            {
                var folder = Path.Combine(stage, Path.GetFileName(n.Source.TrimEnd('/', '\\')));
                SkillManager.CopyDir(n.Source, folder);
                foreach (var (file, text) in typed)
                {
                    File.WriteAllText(Path.Combine(folder, file), SetupSync.Restyle(text, null));
                }

                SkillManager.Install(folder, Path.GetDirectoryName(n.Dest)!, note, ChangeKind.Sync);
            }
            else
            {
                var file = Path.Combine(stage, Path.GetFileName(n.Source));
                File.WriteAllText(file, typed.TryGetValue("", out var text) ? SetupSync.Restyle(text, null) : File.ReadAllText(n.Source));
                SetupSync.Create(file, n.Dest, note, DataFolder.Backups);
            }

            _edits.Clear();
            ResetSides();
            _copied = n.Dest + " · Settings › History can undo it.";
            _left = int.MinValue;
            x.Rescan();
            x.Go("Setup:" + _key);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            await Dialogs.Message(x.Owner, "Not copied", e.Message);
        }
        finally
        {
            Directory.Delete(stage, true);
        }
    }
}
