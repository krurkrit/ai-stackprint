// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>Config file viewer: read-only with highlighting; Edit → Save (validate, conflict check, backup) or Cancel. Folders show their entries.</summary>
internal class ConfigPanel : StackPanel
{
    private readonly Ctx _x;
    private readonly string _path;
    private readonly string _app;
    private readonly CodeView? _code;
    private readonly StackPanel _bar = new()
    {
        Orientation = Orientation.Horizontal,
        Spacing = Space.M
    };
    private readonly TextBlock _status = Txt("", TextSize.Description, false, Muted).With(t =>
    {
        t.VerticalAlignment = VerticalAlignment.Center;
        t.TextWrapping = Avalonia.Media.TextWrapping.NoWrap;
    });
    private ConfigEditor.Stamp? _stamp;
    private string _original = "";

    /// <param name="app">The app whose file it is, as shown (kept in the change's record).</param>
    public ConfigPanel(Ctx x, string path, string app)
    {
        _x = x;
        _path = path;
        _app = app;
        Spacing = Space.M;
        if (Directory.Exists(path))
        {
            Children.Add(Txt(T.Get("editor.folder"), TextSize.Description, false, Muted));
            Children.Add(Mono(Entries(path)));
            return;
        }
        _code = new CodeView(path) { Height = Heights.ViewerS };
        try
        {
            (_original, _stamp) = ConfigEditor.Read(path);
            _code.Text = _original;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { _status.Text = T.Get("item.cannotRead", ("error", e.Message)); }
        _code.Changed += (_, _) => { if (!_code.ReadOnly) { _status.Text = _code.Text == _original ? T.Get("editor.editing") : T.Get("editor.unsaved"); } };
        var head = new DockPanel { Children = { _bar.With(b => DockPanel.SetDock(b, Dock.Right)), Row(Title(Path.GetFileName(path), TextSize.Body), _status) } };
        Children.Add(head);
        Children.Add(new Border
        {
            CornerRadius = new CornerRadius(Radius.M),
            ClipToBounds = true,
            Child = _code
        });
        ShowBar();
    }

    private static string Entries(string dir)
    {
        try { return string.Join("\n", Directory.EnumerateFileSystemEntries(dir).Select(Path.GetFileName).Order()); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return T.Get("item.cannotRead", ("error", e.Message)); }
    }

    private void ShowBar()
    {
        _bar.Children.Clear();
        if (_code == null || _stamp == null)
        {
            return;
        }

        if (_code.ReadOnly)
        {
            if (ConfigEditor.CanEdit(_path))
            {
                _bar.Children.Add(Btn(T.Get("editor.edit"), Edit, false, "edit"));
            }
            else
            {
                _status.Text = T.Get("editor.tooLarge");
            }
        }
        else
        {
            _bar.Children.Add(Btn(T.Get("common.cancel"), Cancel));
            _bar.Children.Add(Btn(T.Get("common.save"), Save, true, "save"));
        }
    }

    private void Edit()
    {
        _code!.ReadOnly = false;
        _status.Text = T.Get("editor.editing");
        ShowBar();
    }

    private void Cancel()
    {
        _code!.Text = _original;
        _code.ReadOnly = true;
        _status.Text = "";
        ShowBar();
    }

    private void Save() => Fire.Forget(SaveAsync());

    private async Task SaveAsync()
    {
        if (_code!.Text == _original)
        {
            Cancel();
            return;
        }
        if (ConfigEditor.Validate(_path, _code.Text) is { } error)
        {
            await Dialogs.Message(_x.Owner, T.Get("editor.notSaved"), T.Get(error));
            return;
        }
        if (!await Dialogs.Confirm(_x.Owner, T.Get("editor.save.title", ("file", Path.GetFileName(_path))),
                T.Get("editor.save.text", ("path", _path), ("backups", DataFolder.Backups)), T.Get("common.save")))
        {
            return;
        }

        try
        {
            var backup = ConfigEditor.Save(_path, _code.Text, _stamp!, new ChangeNote(_app, Path.GetFileName(_path), "Saved in the editor"));
            (_original, _stamp) = ConfigEditor.Read(_path);
            _code.ReadOnly = true;
            _status.Text = T.Get("editor.saved");
            ToolTip.SetTip(_status, backup);
            ShowBar();
        }
        catch (FileChangedException e)
        {
            if (await Dialogs.Confirm(_x.Owner, T.Get("editor.changed"), T.Get("editor.changed.text", ("error", T.Error(e))), T.Get("editor.reload")))
            {
                (_original, _stamp) = ConfigEditor.Read(_path);
                Cancel();
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            await Dialogs.Message(_x.Owner, T.Get("editor.notSaved"), T.Error(e));
        }
    }
}
