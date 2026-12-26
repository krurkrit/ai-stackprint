// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// A skill the clicked app holds in another version: one button replaces its whole folder with the version on the other side, after a confirm that lists every
/// file replaced, added or removed (<see cref="SetupSync.Replace"/>; the old folder goes to <c>backups/sync-…</c> first). The bar after it offers Restore.
/// </summary>
internal sealed partial class SetupDiffView
{
    private string? _seen;   // the clicked app's skill folder as this page showed it (ChangeBackups.Stamp): a replace is refused when it holds something else
    private bool _stale;   // it changed on disk since: Replace waits for a reload
    private ChangeRecord? _replaced;   // the backup of the replace just made, for Restore on the bar
    private string? _replacedTitle;

    private Control? ReplaceOffer(SetupRow row)
    {
        if (row.Kind != SetupCompare.Skills || _app == null || _left < 0 || _right < 0 || _left == _right || !row.Cells.TryGetValue(_app, out var cell)
            || (cell.Version != _left && cell.Version != _right) || cell.Path is not { } target)
        {
            return null;
        }

        var from = cell.Version == _left ? _right : _left;
        var source = row.Versions[from].Path;
        var app = x.AppName(_app);
        var letter = (char)('A' + from);
        var title = row.Versions[cell.Version].Edited < row.Versions[from].Edited ? T.Get("sync.older", ("app", app)) : T.Get("sync.different", ("app", app));
        if (x.S.Def(_app) is not { } def)
        {
            return null;
        }

        var why = SetupSync.CannotReplace(target, def) is { } not ? T.Get(not) : _stale ? T.Get("sync.stale") : null;
        var button = Btn(T.Get("sync.replace", ("app", app)), () => Fire.Forget(ReplaceAsync(row.Name, def, source, target, letter)), true);
        button.IsEnabled = why == null;
        if (why != null)
        {
            return _stale ? Offer(title, why, button, Btn(T.Get("sync.reload"), Reload, false, "arrow_sync")) : Offer(title, why, button);
        }

        _seen ??= ChangeBackups.Stamp(target);
        return Offer(title, T.Get("sync.replace.offer", ("path", target), ("letter", letter.ToString()), ("changes", SetupSync.Summary(SetupSync.ReplaceFiles(target, source)))), button);
    }

    private void Reload()
    {
        (_stale, _seen) = (false, null);
        x.Rescan();
        x.Go("Setup:" + _key);
    }

    private Control Replaced() => Offer(_replacedTitle!, T.Get("sync.replaced.backup", ("what", _replaced!.What), ("folder", _replaced.Folder)),
        Btn(T.Get("sync.restore"), () => Fire.Forget(UndoAsync()), false, "arrow_reset"), Btn(T.Get("sync.back"), () => x.Go("Setup")));

    private async Task UndoAsync()
    {
        if (_replaced is { } b && await ChangeRestore.AskAsync(x, b))
        {
            (_replaced, _seen) = (null, null);
            x.Go("Setup:" + _key);
        }
    }

    private async Task ReplaceAsync(string name, AppDefinition def, string source, string target, char letter)
    {
        var app = def.Name;
        var files = SetupSync.ReplaceFiles(target, source);
        var lines = string.Join("\n", files.Take(Listed).Select(f => "• " + f.State switch
        {
            SetupFileState.Changed => T.Get("sync.replace.changed", ("file", f.Name)),
            SetupFileState.OnlyRight => T.Get("sync.replace.added", ("file", f.Name)),
            _ => T.Get("sync.replace.removed", ("file", f.Name))
        }));
        var more = files.Count > Listed ? "\n" + T.Get("sync.andMore", ("number", files.Count - Listed)) : "";
        var hidden = Directory.EnumerateFileSystemEntries(target).Any(p => Path.GetFileName(p).StartsWith('.')) ? "\n\n" + T.Get("sync.replace.hidden") : "";
        var shared = Shared(target) ? "\n\n" + T.Get("sync.replace.shared", ("letter", letter.ToString())) : "";
        var message = T.Get("sync.replace.text", ("app", app), ("letter", letter.ToString())) + $"\n\n{target}\n{lines}{more}\n\n"
            + T.Get("sync.replace.backup", ("path", Path.Combine(DataFolder.Backups, "sync-…"))) + hidden + shared + "\n\n" + T.Get("sync.replace.trust");
        if (!await Dialogs.Confirm(x.Owner, T.Get("sync.replace.title", ("name", name), ("app", app)), message, T.Get("sync.replace.button")))
        {
            return;
        }

        try
        {
            var folder = SetupSync.Replace(source, target, def, _seen, DataFolder.Backups, name);
            _replaced = ChangeBackups.List(DataFolder.Backups).FirstOrDefault(b => b.Folder == folder);
            _replacedTitle = T.Get("sync.replaced", ("app", app), ("letter", letter.ToString()));
            _seen = null;
            x.Rescan();
            x.Go("Setup:" + _key);
        }
        catch (SyncConflictException e)
        {
            _stale = true;
            await Dialogs.Message(x.Owner, T.Get("sync.notReplaced"), T.Error(e));
            _body.Content = Compose();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            await Dialogs.Message(x.Owner, T.Get("sync.notReplaced"), T.Error(e), warn: true);
            x.Rescan();
            x.Go("Setup:" + _key);
        }
    }

    /// <summary>The folder sits in an app's Shared agents folder, which other apps read too.</summary>
    private bool Shared(string target) => x.S.Defs.Any(d => d.SharedSkills is { } s
        && string.Equals(Path.GetFullPath(Path.GetDirectoryName(target)!), Path.GetFullPath(PathUtil.Expand(s)), StringComparison.OrdinalIgnoreCase));
}
