// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// Images of a previewed document (raster or SVG): from its folder, or from the web while <see cref="Pictures.Web"/> is on. One that is
/// not loaded, or that cannot be drawn, shows its text as a link.
/// </summary>
internal static partial class MarkdownView
{
    private const long MaxImage = 5 << 20;

    private static Control Picture(MdImage image, Pictures from, Action<string> link)
    {
        var hash = image.Source.IndexOf("#w=", StringComparison.Ordinal);   // the HTML width, see MarkdownLite.FromHtml
        var source = hash < 0 ? image.Source : image.Source[..hash];
        var width = hash >= 0 && int.TryParse(image.Source[(hash + 3)..], out var w) && w > 0 ? w : double.PositiveInfinity;
        if (!WebImages.IsWeb(source))
        {
            return Load(from.File(source)) is { } local ? Shown(image, local.Bitmap, Math.Min(width, local.Width), link) : Fallback(image, source, link);
        }

        if (!from.Web)
        {
            return Fallback(image, source, link);
        }

        var host = new ContentControl { Content = Busy.Spinner(IconSize.S) };
        Fire.Forget(FetchAsync(host, image, source, width, link));
        return host;
    }

    private static async Task FetchAsync(ContentControl host, MdImage image, string source, double width, Action<string> link)
    {
        var bytes = await WebImages.Get(source);
        var drawn = bytes == null ? null : Decode(() => new MemoryStream(bytes));
        host.Content = drawn is { } d ? Shown(image, d.Bitmap, Math.Min(width, d.Width), link) : Fallback(image, source, link);
    }

    private static Control Shown(MdImage image, Bitmap bitmap, double width, Action<string> link)
    {
        var picture = new Image { Source = bitmap, Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly, MaxHeight = Heights.ViewerL, MaxWidth = width };
        if (image.Alt != "")
        {
            ToolTip.SetTip(picture, image.Alt);
        }

        if (image.Link is { } url)
        {
            picture.Cursor = Hand;
            picture.PointerReleased += (_, _) => link(url);
            picture.Keys(() => link(url));
        }

        return picture;
    }

    /// <summary>The image's text (or "image") as a link: to where the image leads, or to a web image itself.</summary>
    private static SelectableTextBlock Fallback(MdImage image, string source, Action<string> link)
    {
        var url = image.Link ?? (WebImages.IsWeb(source) ? source : null);
        return Rich(() => [new MdRun(image.Alt == "" ? "image" : image.Alt, Url: url)], TextSize.Body, Body, link);
    }

    private static (Bitmap Bitmap, double Width)? Load(string? path) => path == null ? null : Decode(() =>
    {
        var s = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        if (s.Length <= MaxImage)
        {
            return s;
        }

        s.Dispose();
        throw new IOException(T.Get("file.imageTooLarge"));
    });

    /// <summary>A raster image as it is (no width of its own), or else an SVG.</summary>
    private static (Bitmap Bitmap, double Width)? Decode(Func<Stream> open)
    {
        try
        {
            using var s = open();
            if (IsMarkup(s))   // told by its content: a badge's address has no ".svg"
            {
                return SvgPicture.Draw(s);
            }

            return (new Bitmap(s), double.PositiveInfinity);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException or InvalidOperationException)
        {
            return null;
        }
    }

    private static bool IsMarkup(Stream s)
    {
        var head = new byte[64];
        var n = s.ReadAtLeast(head, head.Length, false);
        s.Position = 0;
        return System.Text.Encoding.UTF8.GetString(head, 0, n).TrimStart('\uFEFF', ' ', '\t', '\r', '\n').StartsWith('<');
    }
}
