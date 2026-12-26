// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>For a skill: the list of its files, to pick the one the two editors show (a file with typed changes says so).</summary>
internal sealed partial class SetupDiffView
{
    private Control? Files(SetupRow row)
    {
        if (row.Kind != SetupCompare.Skills)
        {
            return null;
        }

        List<(string Name, string What, bool Warn)> entries;
        if (_left >= 0 && _right >= 0 && Directory.Exists(row.Versions[_left].Path) && Directory.Exists(row.Versions[_right].Path))
        {
            entries = [.. SetupFiles.Compare(row.Versions[_left].Path, row.Versions[_right].Path).Select(f => (f.Name, State(f.State) + (IsEdited(row, f.Name) ? " · " + T.Get("sync.edited") : ""), f.State != SetupFileState.Same))];
        }
        else if (NewCopy(row) is { Why: null } n && Directory.Exists(n.Source))
        {
            entries = [.. SkillManager.Files(n.Source).Select(f => (f, IsEdited(row, f) ? T.Get("sync.edited") : SetupDiff.IsBinary(n.Source, f) ? T.Get("sync.file.binary") : T.Get("sync.file.asItIs"), false))];
        }
        else
        {
            return null;
        }

        _file ??= (entries.FirstOrDefault(f => f.Warn) is { Name: not null } first ? first : entries.FirstOrDefault()).Name;
        var list = new StackPanel();
        foreach (var (name, what, warn) in entries)
        {
            var item = new Border { Padding = new Thickness(Space.M, Space.XS), Cursor = Hand, CornerRadius = new CornerRadius(Radius.S), Child = Row(Txt(name, TextSize.Body, name == _file), Txt(what, TextSize.Description, false, warn ? WarningKey : Muted)) };
            if (name == _file)
            {
                item.Themed(Border.BackgroundProperty, Selected);
            }

            void Pick()
            {
                if (name != _file)
                {
                    (_file, _at) = (name, -1);
                    ResetSides();
                    Dispatcher.UIThread.Post(() => _body.Content = Compose());   // posted: the list is rebuilt
                }
            }

            item.PointerReleased += (_, _) => Pick();
            item.Keys(Pick);
            list.Children.Add(item);
        }

        return Card(new ScrollViewer { MaxHeight = Sizes.DiffFiles, Content = list });
    }

    /// <summary>True when a side has typed changes in the file.</summary>
    private bool IsEdited(SetupRow row, string file)
    {
        var apps = new[] { _left, _right }.Where(v => v >= 0).Select(v => row.Versions[v].Apps[0]).Append(_app ?? "").ToHashSet();
        return _edits.Keys.Any(k => k.File == file && apps.Contains(k.App));
    }

    private static string State(SetupFileState s) => s switch { SetupFileState.Changed => T.Get("sync.file.changed"), SetupFileState.OnlyLeft => T.Get("sync.file.left"), SetupFileState.OnlyRight => T.Get("sync.file.right"), _ => T.Get("sync.file.same") };
}
