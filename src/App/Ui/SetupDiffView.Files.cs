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
            entries = [.. SetupFiles.Compare(row.Versions[_left].Path, row.Versions[_right].Path).Select(f => (f.Name, State(f.State) + EditedNote(row, f.Name), f.State != SetupFileState.Same))];
        }
        else if (NewCopy(row) is { Why: null } n && Directory.Exists(n.Source))
        {
            entries = [.. SkillManager.Files(n.Source).Select(f => (f, EditedNote(row, f, "copied as it is") is { Length: > 0 } e ? e : SetupDiff.IsBinary(n.Source, f) ? "binary: copied as it is" : "copied as it is", false))];
        }
        else
        {
            return null;
        }

        _file ??= (entries.FirstOrDefault(f => f.Warn) is { Name: not null } first ? first : entries.FirstOrDefault()).Name;
        var list = new StackPanel();
        foreach (var (name, what, warn) in entries)
        {
            var item = new Border { Padding = new Thickness(Space.M, Space.XS), Cursor = Hand, CornerRadius = new CornerRadius(Radius.S), Child = Row(Txt(name, TextSize.Body, name == _file), Txt(what, TextSize.Small, false, warn ? WarningKey : Muted)) };
            if (name == _file)
            {
                item.Themed(Border.BackgroundProperty, Selected);
            }

            void Pick()
            {
                if (name != _file)
                {
                    (_file, _at) = (name, -1);
                    Array.Clear(_editing);
                    Dispatcher.UIThread.Post(() => _body.Content = Compose());   // posted: the list is rebuilt
                }
            }

            item.PointerReleased += (_, _) => Pick();
            item.Keys(Pick);
            list.Children.Add(item);
        }

        return Card(new ScrollViewer { MaxHeight = Sizes.DiffFiles, Content = list });
    }

    /// <summary>", edited" when a side has typed changes in the file; <paramref name="plain"/> is said otherwise (nothing by default).</summary>
    private string EditedNote(SetupRow row, string file, string plain = "")
    {
        var apps = new[] { _left, _right }.Where(v => v >= 0).Select(v => row.Versions[v].Apps[0]).Append(_app ?? "").ToHashSet();
        var edited = _edits.Keys.Any(k => k.File == file && apps.Contains(k.App));
        return edited ? (plain.Length > 0 ? "edited" : " · edited") : plain;
    }

    private static string State(SetupFileState s) => s switch { SetupFileState.Changed => "changed", SetupFileState.OnlyLeft => "only on the left", SetupFileState.OnlyRight => "only on the right", _ => "same" };
}
