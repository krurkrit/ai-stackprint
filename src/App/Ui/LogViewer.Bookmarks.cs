// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>The Bookmarks button: the errors of this file and the steps you starred or wrote a note on; a click goes to the step.</summary>
internal partial class LogViewer
{
    private StepContext? _marks;   // what the steps of the open file can do: bookmarks (not while the file is shown cut to its end) and links

    private void ReadMarks() => _marks = _file == null ? null : new StepContext(_x.S.State, _file.Path, _linesOk, Link);

    /// <summary>Where a thing a step points at is shown in the app: a model on the Models page, a skill on the Skills page, a server on the Servers page; a file opens in its program.</summary>
    private (string Label, Action Go)? Link(StepRef r) => r.Kind switch
    {
        "model" => (T.Get("viewer.link.model", ("name", r.Value)), () => _x.Go("Models:" + (ModelCatalog.PricedAs(r.Value) ?? r.Value))),
        "skill" => (T.Get("viewer.link.skill", ("name", r.Value)), () => _x.Browse("Skill", null, r.Value)),
        "mcp" => (T.Get("viewer.link.server", ("name", r.Value)), () => _x.Go("Mcp")),
        "file" when Path.IsPathRooted(r.Value) && File.Exists(r.Value) => (T.Get("viewer.link.file", ("name", Path.GetFileName(r.Value))), () => PathUtil.OpenFile(r.Value)),
        _ => null
    };

    /// <summary>The toolbar button; null when no session is shown as steps.</summary>
    private Button? BookmarksButton()
    {
        if (!ShowReadable)
        {
            return null;
        }

        var button = IconBtn("bookmark", T.Get("viewer.marks"), () => { });
        button.Click += (_, _) => ShowBookmarks(button);
        return button;
    }

    private void ShowBookmarks(Control anchor)
    {
        var flyout = new Flyout();
        flyout.Content = new ScrollViewer { MaxHeight = Heights.Viewer, Content = MarksList(flyout.Hide) };
        flyout.ShowAt(anchor);
    }

    /// <summary>The popup's content: the errors (a failed tool result, or an error line of a text log), then the bookmarks and notes.</summary>
    internal StackPanel MarksList(Action close)
    {
        var list = new StackPanel { Spacing = Space.XXS, Margin = new Thickness(Space.M), Width = Widths.Popup };
        var errors = _readable?.Steps.Where(e => e.IsError).ToList() ?? [];
        if (errors.Count > 0)
        {
            list.Children.Add(Txt(T.Get("viewer.errors", ("number", errors.Count)), TextSize.Badge, true, Muted));
            foreach (var e in errors)
            {
                var step = e;
                list.Children.Add(MarkRow("warning", Txt(Preview(e), TextSize.Description).With(t => t.TextTrimming = Avalonia.Media.TextTrimming.CharacterEllipsis), () => RevealStep(step, smooth: true), close));
            }
        }

        if (IsLines)
        {
            if (errors.Count == 0)
            {
                list.Children.Add(Txt(T.Get("viewer.noErrors"), TextSize.Description, false, Muted));
            }

            return list;
        }

        var marks = _marks?.All() ?? [];
        list.Children.Add(Txt(T.Get("viewer.marks.title"), TextSize.Badge, true, Muted).With(t => t.Margin = new Thickness(0, errors.Count > 0 ? Space.S : 0, 0, 0)));
        if (_marks is not { CanMark: true })
        {
            list.Children.Add(Txt(T.Get("viewer.marks.tooLong"), TextSize.Description, false, Muted));
        }
        else if (marks.Count == 0)
        {
            list.Children.Add(Txt(T.Get("viewer.marks.none"), TextSize.Description, false, Muted));
        }

        foreach (var b in marks)
        {
            var row = new StackPanel
            {
                Children = { Txt((IsSession(b.File) ? "" : T.Get("viewer.subAgent") + " · ") + T.Get("viewer.lineOf", ("number", b.Line), ("text", b.Preview)), TextSize.Description).With(t => t.TextTrimming = Avalonia.Media.TextTrimming.CharacterEllipsis) }
            };
            if (b.Note != null)
            {
                row.Children.Add(Txt(b.Note, TextSize.Description, false, Muted).With(t => t.TextWrapping = Avalonia.Media.TextWrapping.Wrap));
            }

            var (source, line) = (IsSession(b.File) ? null : b.File, b.Line);
            list.Children.Add(MarkRow(b.Starred ? "bookmark_filled" : "document_edit", row, () => GoToStepLine(source, line), close));
        }

        return list;
    }

    private static string Preview(LogEntry e)
    {
        var text = (e.Text ?? "").Split((char)10).FirstOrDefault(l => l.Trim().Length > 0)?.Trim() ?? "";
        var from = e.Source == null ? "" : LineLogs.IsLevel(e.Role) ? Path.GetFileName(e.Source) + " · " : T.Get("viewer.subAgent") + " · ";   // another part of a text log, or a sub-agent's file
        var line = e.Line is > 0 ? from + T.Get("viewer.line", ("number", e.Line)) + " · " : "";
        return line + (e.Tool != null && e.Role != "tool" ? e.Tool + " · " : "") + (text.Length > 160 ? text[..160] : text);
    }

    /// <summary>One clickable row of the popup: an icon and a text; the click closes the popup and goes to the step.</summary>
    private static Border MarkRow(string icon, Control content, Action go, Action close)
    {
        var border = new Border
        {
            Child = Row(Icon(icon, IconSize.S).Themed(Avalonia.Controls.Documents.TextElement.ForegroundProperty, Accent), content),
            Padding = new Thickness(Space.S),
            CornerRadius = new CornerRadius(Radius.S),
            Cursor = Hand,
            Background = Avalonia.Media.Brushes.Transparent
        };
        border.Hover();
        border.PointerReleased += (_, _) =>
        {
            close();
            go();
        };
        return border.Keys(() =>
        {
            close();
            go();
        });
    }

    private bool IsSession(string path) => string.Equals(path, _file?.Path, StringComparison.OrdinalIgnoreCase);

    /// <summary>Scrolls to the step that holds a place (a line of the session file, or of a sub-agent's file) when it is among the steps shown.</summary>
    private void GoToStepLine(string? source, long line)
    {
        if (_readable?.Index.Find(source, line) is { Count: > 0 } && _readable.RevealAt(source, line, FadeSeconds, smooth: true))
        {
            return;
        }

        if (source == null && _span != null)
        {
            _pending = new SearchHit(line, "", 0, 0);   // outside the part shown: the part around it is read, then it is shown
            GoToPending();
            return;
        }

        _status.Text = T.Get("viewer.stepNotShown");
    }
}
