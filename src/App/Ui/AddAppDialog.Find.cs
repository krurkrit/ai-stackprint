// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;
using Avalonia.Platform.Storage;

namespace AiStackprint.Ui;

/// <summary>Choosing a folder and finding the app's config files in it, then saving.</summary>
internal partial class AddAppDialog
{
    private async Task BrowseAsync()
    {
        var r = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = "App config folder" });
        if (r.Count > 0 && r[0].TryGetLocalPath() is { } p)
        {
            _folder.Text = p;   // the property change looks into it
        }
    }

    /// <summary>Looks into the folder once typing pauses, off the UI thread; a later look wins over an earlier one still waiting or running.</summary>
    private void Look(string folder) => Fire.Forget(LookAsync(folder));

    private async Task LookAsync(string folder)
    {
        var look = ++_look;
        if (folder.Trim() == "")
        {
            ShowFound([]);
            return;
        }

        _status.Text = "Looking in the folder…";
        await Task.Delay(TypingPause);
        if (look != _look)
        {
            return;   // still typing
        }

        var found = await Task.Run(() => AppFolderProbe.Entries(folder, AppFolderProbe.Look(folder)));
        if (look == _look)
        {
            ShowFound(found);
        }
    }

    /// <summary>Replaces the rows filled in from the last folder with what this one holds; rows the user added or changed stay.</summary>
    private void ShowFound(List<AppEntry> found)
    {
        foreach (var r in _rows.Where(r => r.Found).ToList())
        {
            _rows.Remove(r);
            _lists[r.List].Children.Remove(r.View);
        }

        foreach (var e in found)
        {
            AddEntry(e, true);
        }

        ShowStatus(found.Count);
    }

    private void ShowStatus(int found = 0)
    {
        var folder = (_folder.Text ?? "").Trim();
        _status.Text = folder == "" ? "Detects the app. What it holds is filled in below."
            : found > 0 ? $"Found {found} item{(found == 1 ? "" : "s")}: filled in below."
            : Directory.Exists(PathUtil.Expand(folder)) ? "Nothing known found here. Add rows below."
            : "Folder not found.";
    }

    private void Save()
    {
        var name = (_name.Text ?? "").Trim();
        var folder = (_folder.Text ?? "").Trim();
        if (name == "" || folder == "")
        {
            Refused("Enter the app's name and its config folder.");
            return;
        }

        var def = AppFolderProbe.Build(name, _cat.SelectedItem as string ?? "custom", folder, Entries);
        if (AppCatalog.Refuse(def) is { } why)
        {
            Refused(why);   // a tool AI Stackprint already supports: no second copy of it
            return;
        }

        Close(def);
    }

    private void Refused(string why)
    {
        _refused.Text = why;
        _refused.IsVisible = true;
    }
}
