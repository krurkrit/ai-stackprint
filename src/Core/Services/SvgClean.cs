// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Xml;
using System.Xml.Linq;

namespace AiStackprint.Services;

/// <summary>
/// An SVG with everything that names a file or an address taken out, so drawing it can reach nothing: the drawing library's own settings
/// do not stop web fonts. Kept: references inside the file ("#id") and embedded raster images.
/// </summary>
public static class SvgClean
{
    private static readonly string[] _embedded = ["data:image/png;", "data:image/jpeg;", "data:image/gif;"];

    /// <summary>The cleaned document; null when this is not an SVG.</summary>
    public static byte[]? Clean(Stream svg)
    {
        try
        {
            // the DTD is skipped and nothing outside the stream is resolved
            using var reader = XmlReader.Create(svg, new XmlReaderSettings { DtdProcessing = DtdProcessing.Ignore, XmlResolver = null });
            var doc = XDocument.Load(reader);
            if (doc.Root is not { } root || root.Name.LocalName != "svg")
            {
                return null;
            }

            doc.DescendantNodes().OfType<XProcessingInstruction>().ToList().ForEach(p => p.Remove());   // xml-stylesheet
            root.Descendants().Where(Loads).ToList().ForEach(e => e.Remove());
            foreach (var element in root.DescendantsAndSelf())
            {
                element.Attributes().Where(Reaches).ToList().ForEach(a => a.Remove());
            }

            using var to = new MemoryStream();
            doc.Save(to);
            return to.ToArray();
        }
        catch (XmlException)
        {
            return null;
        }
    }

    /// <summary>SVG fonts, and style sheets with an at-rule, an escape (which can spell one) or an outside url().</summary>
    private static bool Loads(XElement e) =>
        e.Name.LocalName.StartsWith("font", StringComparison.OrdinalIgnoreCase)
        || (e.Name.LocalName == "style" && (e.Value.Contains('@') || Outside(e.Value)));

    private static bool Reaches(XAttribute a)
    {
        if (a.IsNamespaceDeclaration)
        {
            return false;
        }

        if (a.Name.LocalName is "href" or "src")
        {
            var to = a.Value.Trim();
            return !to.StartsWith('#') && !_embedded.Any(p => to.StartsWith(p, StringComparison.OrdinalIgnoreCase));
        }

        return a.Name == XNamespace.Xml + "base" || Outside(a.Value);
    }

    /// <summary>CSS that may name something outside the file: an escape, or a url() that is not "#id".</summary>
    private static bool Outside(string css)
    {
        if (css.Contains('\\'))
        {
            return true;
        }

        for (var i = css.IndexOf("url(", StringComparison.OrdinalIgnoreCase); i >= 0; i = css.IndexOf("url(", i + 4, StringComparison.OrdinalIgnoreCase))
        {
            if (!css.AsSpan(i + 4).TrimStart(" \t\r\n\"'").StartsWith("#"))
            {
                return true;
            }
        }

        return false;
    }
}
