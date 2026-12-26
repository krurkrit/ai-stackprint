// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// The clicked file under the table: rendered, its links opening in the same preview; or, when the app's launch files go over its limit inside it,
/// as text with the part past the limit tinted in the danger color (<see cref="CodeView.Mark"/>) and a line that says what it means.
/// </summary>
internal partial class ContextSection
{
    private Border Preview(string path, AppDefinitionRef app, ContextReport r)
    {
        var over = r.Files.Where(f => f.Path == path).Select(f => (File: f, From: r.OverFrom(f))).FirstOrDefault(o => o.From != null);
        var (title, body) = over.From is { } from ? (Over(app, r, over.File), Marked(path, r, from)) : ((Control?)null, Rendered(path));
        var head = Row(Txt(ShortPath(path), TextSize.Path, true).With(t => t.FontFamily = PathFont), IconBtn("open", T.Get("common.openFile"), () => PathUtil.OpenFile(path)),
            IconBtn("copy", T.Get("library.copyPath"), () => Toast.Copy(x.Owner, path)));
        var sp = new StackPanel { Spacing = Space.M, Children = { head } };
        if (title != null)
        {
            sp.Children.Add(title);
        }

        sp.Children.Add(body);
        return new Border
        {
            CornerRadius = new CornerRadius(Radius.L),
            Padding = new Thickness(Space.XL),
            Child = sp
        }.Themed(Border.BackgroundProperty, Surface);
    }

    /// <summary>"In red: past Codex CLI's 32,768-byte limit, not loaded." (Codex cuts there) or "… past Claude Code's 40,000-character limit." (it warns).</summary>
    private static Control Over(AppDefinitionRef app, ContextReport r, ContextFile f)
    {
        (string, object)[] values = [("app", app.Name), ("limit", r.Limit ?? 0)];
        var text = r.Unit == "bytes"
            ? f.Cut ? T.Get("context.red.bytes.cut", values) : T.Get("context.red.bytes", values)
            : f.Cut ? T.Get("context.red.characters.cut", values) : T.Get("context.red.characters", values);
        return Row(Icon("warning", IconSize.S).Themed(Avalonia.Controls.Documents.TextElement.ForegroundProperty, ErrorMark),
            Txt(text, TextSize.Description, false, ErrorKey).With(t => t.TextWrapping = Avalonia.Media.TextWrapping.Wrap));
    }

    /// <summary>The file as text, the part from <paramref name="from"/> (in the report's unit) tinted, scrolled so the first tinted line shows (in the middle, the loaded text above it).</summary>
    private static CodeView Marked(string path, ContextReport r, long from)
    {
        var text = FileView.Read(path);
        var offset = r.CharOffset(text, from);
        var code = new CodeView(path) { Text = text, Height = Heights.Viewer, VerticalAlignment = VerticalAlignment.Top };
        code.Mark(offset, ErrorTint);
        var line = text.AsSpan(0, offset).Count('\n') + 1;
        code.Loaded += (_, _) => Avalonia.Threading.Dispatcher.UIThread.Post(() => code.ScrollToLine(line),
            Avalonia.Threading.DispatcherPriority.Loaded);   // after the editor's first layout, as the log viewer does
        return code;
    }

    /// <summary>The file rendered (Markdown); a relative link to a file opens that file in this preview.</summary>
    private Control Rendered(string path)
    {
        var view = FileView.Show(path, false, link =>
        {
            if (SkillDoc.IsExternal(link))
            {
                PathUtil.OpenFile(link);
                return;
            }

            try
            {
                var target = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(path) ?? "", Uri.UnescapeDataString(link.Split('#')[0])));
                if (File.Exists(target))
                {
                    _preview = target;
                    if (_last != null)
                    {
                        _host.Content = Show(_last);
                    }
                }
            }
            catch (Exception e) when (e is ArgumentException or NotSupportedException or PathTooLongException) { }
        }, out var scrolls);
        return scrolls ? new ScrollViewer { Content = view, MaxHeight = Heights.Viewer } : view.With(v => v.Height = Heights.Viewer);
    }
}
