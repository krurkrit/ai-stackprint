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
        var title = app + (row.Versions[cell.Version].Edited < row.Versions[from].Edited ? " has an older copy." : " has a different copy.");
        if (x.S.Def(_app) is not { } def)
        {
            return null;
        }

        var why = SetupSync.CannotReplace(target, def) ?? (_stale ? "It changed on disk after this page opened. Reload to compare again." : null);
        var button = Btn($"Replace {app}'s copy…", () => Fire.Forget(ReplaceAsync(row.Name, def, source, target, letter)), true);
        button.IsEnabled = why == null;
        if (why != null)
        {
            return _stale ? Offer(title, why, button, Btn("Reload", Reload, false, "arrow_sync")) : Offer(title, why, button);
        }

        _seen ??= ChangeBackups.Stamp(target);
        return Offer(title, $"Replace all of {target} with version {letter}: {SetupSync.Summary(SetupSync.ReplaceFiles(target, source))}.", button);
    }

    private void Reload()
    {
        (_stale, _seen) = (false, null);
        x.Rescan();
        x.Go("Setup:" + _key);
    }

    private Control Replaced() => Offer(_replacedTitle!, $"{_replaced!.What} · backup in {_replaced.Folder}",
        Btn("Restore", () => Fire.Forget(UndoAsync()), false, "arrow_reset"), Btn("Back to Agents sync", () => x.Go("Setup")));

    private async Task UndoAsync()
    {
        if (_replaced is { } b && await SyncBackupsDialog.RestoreAsync(x, b))
        {
            (_replaced, _seen) = (null, null);
            x.Go("Setup:" + _key);
        }
    }

    private async Task ReplaceAsync(string name, AppDefinition def, string source, string target, char letter)
    {
        var app = def.Name;
        var files = SetupSync.ReplaceFiles(target, source);
        var lines = string.Join("\n", files.Take(Listed).Select(f => $"• {f.Name}  {(f.State == SetupFileState.Changed ? "replaced" : f.State == SetupFileState.OnlyRight ? "added" : "removed (kept in the backup)")}"));
        var more = files.Count > Listed ? $"\nand {files.Count - Listed} more" : "";
        var hidden = Directory.EnumerateFileSystemEntries(target).Any(p => Path.GetFileName(p).StartsWith('.')) ? "\n\nIts hidden files (such as .git) are removed too, and kept in the backup." : "";
        var shared = Shared(target) ? $"\n\nThis is the Shared agents folder: other apps that read it get version {letter} too." : "";
        var message = $"{app}'s copy becomes version {letter}. Its folder is copied to the backups folder first, so Restore can put it back.\n\n{target}\n{lines}{more}"
            + $"\n\nBackup: {Path.Combine(DataFolder.Backups, "sync-…")}{hidden}{shared}\n\nA skill can contain scripts that the app may run. Replace only with a copy you trust.";
        if (!await Dialogs.Confirm(x.Owner, $"Replace {name} in {app}?", message, "Replace"))
        {
            return;
        }

        try
        {
            var folder = SetupSync.Replace(source, target, def, _seen, DataFolder.Backups, name);
            _replaced = ChangeBackups.List(DataFolder.Backups).FirstOrDefault(b => b.Folder == folder);
            _replacedTitle = $"Replaced {app}'s copy with version {letter}.";
            _seen = null;
            x.Rescan();
            x.Go("Setup:" + _key);
        }
        catch (SyncConflictException e)
        {
            _stale = true;
            await Dialogs.Message(x.Owner, "Not replaced", e.Message);
            _body.Content = Compose();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            await Dialogs.Message(x.Owner, "Not replaced", e.Message, warn: true);
            x.Rescan();
            x.Go("Setup:" + _key);
        }
    }

    /// <summary>The folder sits in an app's Shared agents folder, which other apps read too.</summary>
    private bool Shared(string target) => x.S.Defs.Any(d => d.SharedSkills is { } s
        && string.Equals(Path.GetFullPath(Path.GetDirectoryName(target)!), Path.GetFullPath(PathUtil.Expand(s)), StringComparison.OrdinalIgnoreCase));
}
