// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Media.Imaging;

using SkiaSharp;

using Svg;
using Svg.Skia;

namespace AiStackprint.Ui;

/// <summary>
/// An SVG drawn as a bitmap. It is a document that may name other files and addresses: none is ever followed, so showing one reads
/// and asks nothing else.
/// </summary>
internal static class SvgPicture
{
    private const float Sharpness = 2;   // drawn at twice its size, for scaled screens
    private const float MaxSide = 2048;

    static SvgPicture()
    {
        SvgDocument.DisableDtdProcessing = true;
        SvgDocument.ResolveExternalImages = ExternalType.None;
        SvgDocument.ResolveExternalElements = ExternalType.None;
        SvgDocument.ResolveExternalXmlEntites = ExternalType.None;
    }

    /// <summary>The bitmap and the width the SVG asks to be shown at; null when it cannot be drawn.</summary>
    public static (Bitmap Bitmap, double Width)? Draw(Stream stream)
    {
        try
        {
            if (SvgClean.Clean(stream) is not { } clean)
            {
                return null;
            }

            using var svg = new SKSvg();
            if (svg.Load(new MemoryStream(clean)) is not { } picture || picture.CullRect is not { Width: >= 1, Height: >= 1 } size)
            {
                return null;
            }

            var scale = Math.Min(Sharpness, MaxSide / Math.Max(size.Width, size.Height));
            using var png = new MemoryStream();
            if (!svg.Save(png, SKColors.Transparent, SKEncodedImageFormat.Png, 100, scale, scale))
            {
                return null;
            }

            png.Position = 0;
            return (new Bitmap(png), size.Width);
        }
#pragma warning disable CA1031 // a file from anywhere, read by a parser that throws what it likes
        catch (Exception)
#pragma warning restore CA1031
        {
            return null;
        }
    }
}
