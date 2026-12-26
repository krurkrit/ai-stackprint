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

        if (!await Dialogs.Confirm(x.Owner, T.Get("sync.discard.title"), T.Get("sync.discard.page"), T.Get("sync.discard"), true))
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
        var list = string.Join("\n", writes.Take(Listed).Select(w => "• " + w.File)) + (writes.Count > Listed ? "\n" + T.Get("sync.andMore", ("number", writes.Count - Listed)) : "");
        if (!await Dialogs.Confirm(x.Owner, T.Get("sync.save.title"), T.Get("sync.save.text") + "\n" + list + "\n\n" + T.Get("sync.save.backup"), T.Get("common.save")))
        {
            return;
        }

        try
        {
            var backup = SetupSync.Write(writes, DataFolder.Backups, null, string.Join(", ", apps), _row.Name, what);
            _edits.Clear();
            ResetSides();
            await Dialogs.Message(x.Owner, T.Get("sync.saved"), T.Get("sync.saved.text", ("folder", backup)));
            _left = int.MinValue;
            x.Rescan();
            x.Go("Setup:" + _key);
        }
        catch (IOException e)
        {
            await Dialogs.Message(x.Owner, T.Get("sync.notSaved"), T.Error(e));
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
        var yours = typed.Count == 0 ? T.Get("sync.create.asItIs") : T.Get("sync.create.yourFiles", ("count", typed.Count));
        var files = n.Skill ? SkillManager.Files(n.Source) : [Path.GetFileName(n.Dest)];
        var list = string.Join("\n", files.Take(Listed).Select(f => "• " + (typed.ContainsKey(n.Skill ? f : "") ? T.Get("sync.create.yourText", ("file", f)) : f)));
        var more = files.Count > Listed ? "\n" + T.Get("sync.andMore", ("number", files.Count - Listed)) : "";
        var others = n.Skill ? (n.Def.SharedSkills != null ? "\n\n" + T.Get("sync.create.sharedFolder") : "")
            : Sharing(n.Def.Id, n.Dest) is { Length: > 0 } also ? "\n\n" + T.Get("sync.create.alsoRead", ("apps", string.Join(", ", also))) : "";
        var message = (n.Skill ? T.Get("sync.create.folder", ("content", yours)) : T.Get("sync.create.file", ("content", yours))) + $"\n\n{n.Dest}\n{list}{more}{others}"
            + (n.Skill ? "\n\n" + T.Get("sync.create.trust") : "");
        if (!await Dialogs.Confirm(x.Owner, T.Get("sync.create.title"), message, T.Get("sync.create.button")))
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
            _copied = T.Get("sync.copied.undo", ("path", n.Dest));
            _left = int.MinValue;
            x.Rescan();
            x.Go("Setup:" + _key);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            await Dialogs.Message(x.Owner, T.Get("sync.notCopied"), T.Error(e));
        }
        finally
        {
            Directory.Delete(stage, true);
        }
    }
}
