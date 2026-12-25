// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Net;
using System.Net.Sockets;
using System.Text;

using AiStackprint.Ui;

using Avalonia.Headless.XUnit;

using Xunit;

namespace AiStackprint.App.Tests;

public sealed class SvgPictureTests
{
    private static Stream Text(string s) => new MemoryStream(Encoding.UTF8.GetBytes(s));

    private static byte[] Png(Stream svg)
    {
        var drawn = SvgPicture.Draw(svg);
        Assert.NotNull(drawn);
        using var to = new MemoryStream();
#pragma warning disable CS0618 // as in ScreenshotTests: the options overload has no public encoder class
        drawn.Value.Bitmap.Save(to);
#pragma warning restore CS0618
        return to.ToArray();
    }

    [AvaloniaFact]
    public void A_badge_is_drawn_at_twice_its_size()
    {
        var drawn = SvgPicture.Draw(Text("<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"90\" height=\"20\"><rect width=\"90\" height=\"20\" fill=\"#4c1\"/></svg>"));

        Assert.Equal((180, 90d), (drawn!.Value.Bitmap.PixelSize.Width, drawn.Value.Width));
    }

    [AvaloniaFact]
    public void A_file_the_svg_names_is_not_read()
    {
        var secret = Path.Combine(Path.GetTempPath(), "stackprint-svg-" + Guid.NewGuid().ToString("N") + ".svg");
        File.WriteAllText(secret, "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"10\" height=\"10\"><rect id=\"r\" width=\"10\" height=\"10\" fill=\"red\"/></svg>");
        try
        {
            const string Open = "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"10\" height=\"10\">";
            var url = new Uri(secret).AbsoluteUri;

            static string Image(string href) => $"{Open}<image href=\"{href}\" width=\"10\" height=\"10\"/></svg>";

            // an image that is not followed looks like one that is not there
            Assert.Equal(Png(Text(Image(url + ".gone"))), Png(Text(Image(url))));
            Assert.Equal(Png(Text(Open + "</svg>")), Png(Text($"{Open}<use href=\"{url}#r\"/></svg>")));
        }
        finally
        {
            File.Delete(secret);
        }
    }

    [AvaloniaFact]
    public void No_address_the_svg_names_is_asked()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var url = $"http://127.0.0.1:{((IPEndPoint)listener.LocalEndpoint).Port}/x";

        foreach (var svg in new[]
        {
            $"<image href=\"{url}\" width=\"10\" height=\"10\"/>",
            $"<use href=\"{url}#r\"/>",
            $"<style>@import url({url}.css);</style><rect width=\"5\" height=\"5\"/>",
            $"<style>@font-face {{ font-family: f; src: url({url}.woff); }}</style><text font-family=\"f\" y=\"9\">a</text>",
            $"<rect width=\"10\" height=\"10\" fill=\"url({url}#g)\"/>",
            $"<style>@\\66ont-face {{ font-family: e; src: url({url}.woff); }}</style><text font-family=\"e\" y=\"9\">a</text>",
            $"<font-face font-family=\"g\"><font-face-src><font-face-uri href=\"{url}.svg#f\"/></font-face-src></font-face><text font-family=\"g\" y=\"9\">a</text>",
            $"<image href=\"data:image/svg+xml;base64,{Convert.ToBase64String(Encoding.UTF8.GetBytes($"<svg xmlns='http://www.w3.org/2000/svg' width='9' height='9'><style>@import url({url}.css);</style></svg>"))}\" width=\"9\" height=\"9\"/>"
        })
        {
            SvgPicture.Draw(Text($"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"10\" height=\"10\">{svg}</svg>"));
            Assert.False(listener.Pending(), svg);
        }

        SvgPicture.Draw(Text($"<?xml-stylesheet href=\"{url}.css\" type=\"text/css\"?><svg xmlns=\"http://www.w3.org/2000/svg\" width=\"10\" height=\"10\"/>"));
        Assert.False(listener.Pending(), "xml-stylesheet");
    }

    [AvaloniaFact]
    public void Something_else_is_not_drawn() => Assert.Null(SvgPicture.Draw(Text("<html>not found</html>")));
}
