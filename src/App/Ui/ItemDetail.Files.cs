// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;
using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>The Content tab: the open file and, on its right, the buttons above the file list; a click there shows that file.</summary>
internal partial class ItemDetail
{
    /// <summary>Draws the Content tab alone, so opening a file does not move the page: the open file, then on its right the buttons over the file list.</summary>
    private void RenderContent()
    {
        var bar = new WrapPanel { ItemSpacing = Space.M, LineSpacing = Space.S };
        if (_back.Count > 0)
        {
            bar.Children.Add(Btn(T.Get("item.back"), GoBack, false, "arrow_left").With(b => ToolTip.SetTip(b, T.Get("item.backTo", ("file", Rel(_back.Peek() ?? MainFile))))));
        }

        Control body;
        if (Current is not { } file)
        {
            body = Txt(T.Get("item.nothing"), TextSize.Description, false, Muted);
        }
        else
        {
            if (FileView.IsMarkdown(file))
            {
                bar.Children.Add(Btn(_raw ? T.Get("item.rendered") : T.Get("item.source"), () =>
                {
                    _raw = !_raw;
                    RenderContent();
                }, false, _raw ? "document_text" : "code"));
            }

            bar.Children.Add(IconBtn("open", T.Get("item.openInApp"), () => PathUtil.OpenFile(file)));
            body = FileView.Open(file, _raw, Link, new Pictures(src => SkillDoc.Resolve(Root, file, src), x.S.Settings.LoadWebImages, () => Fire.Forget(AllowWebImagesAsync())));
        }

        var side = new StackPanel { Spacing = Space.L, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top, Children = { bar, FileTree() } };
        Grid.SetColumn(side, 1);
        _side = side;
        _content.Content = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("3*,*"),   // the content three parts, the file list one, as the Dashboard
            ColumnSpacing = Space.XXL,
            Children = { body, side }
        };
    }

    private async Task AllowWebImagesAsync()
    {
        if (await Dialogs.Confirm(x.Owner, T.Get("item.webImages"), T.Get("item.webImages.text"), T.Get("item.webImages")))
        {
            x.S.Settings.LoadWebImages = true;
            SettingsStore.Save(x.S.Settings);
            RenderContent();
        }
    }

    private string Rel(string? path) => path == null ? "" : Path.GetRelativePath(Root, path);

    private void Open(string file)
    {
        if (!_paths.Equals(file, Current))
        {
            _back.Push(_file);
        }

        _file = _paths.Equals(file, MainFile) ? null : file;
        _raw = false;
        Reveal(file);
        RenderContent();
    }

    private void GoBack()
    {
        if (_back.Count == 0)
        {
            return;
        }

        _file = _back.Pop();
        _raw = false;
        Reveal(Current);
        RenderContent();
    }

    /// <summary>
    /// A link in the open document. Web links open in the browser; files inside the folder open here; a folder opens in the file list.
    /// A link that leaves the folder is not followed here: it asks, then opens that place in the file manager.
    /// </summary>
    private void Link(string link) => Fire.Forget(LinkAsync(link));

    private async Task LinkAsync(string link)
    {
        if (SkillDoc.IsExternal(link))
        {
            PathUtil.OpenFile(link);
            return;
        }
        if (link.StartsWith('#') || Current is not { } from)
        {
            return;
        }

        if (SkillDoc.Resolve(Root, from, link) is { } inside)
        {
            if (Directory.Exists(inside))   // a folder: opened in the file list
            {
                Reveal(Path.Combine(inside, "any"));
                RenderContent();
            }
            else
            {
                Open(inside);
            }

            return;
        }
        string outside;
        try { outside = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(from) ?? Root, Uri.UnescapeDataString(link.Split('#')[0]))); }
        catch (Exception e) when (e is ArgumentException or NotSupportedException or PathTooLongException)
        {
            Toast.Show(T.Get("item.badLink", ("link", link)), "warning");
            return;
        }
        if (await Dialogs.Confirm(x.Owner, T.Get("item.outside"), T.Get("item.outside.text", ("link", link), ("folder", Path.GetFileName(Root)), ("path", outside)), T.Get("item.outside.open")))
        {
            PathUtil.OpenFolder(File.Exists(outside) || Directory.Exists(outside) ? outside : Path.GetDirectoryName(outside) ?? outside);
        }
    }
}
