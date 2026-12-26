// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Net;
using System.Text;

using AiStackprint.Services;

namespace AiStackprint.Languages;

/// <summary>
/// The check as a page for the run summary: errors, then the texts that ask before something is sent, changed or deleted, then the others. All that comes from the pull request is
/// encoded and in HTML tables, so none of it can be markup; past <c>maxBytes</c> the rest is only counted.
/// </summary>
internal static class Report
{
    public static string Write(CheckResult r, int maxBytes = int.MaxValue)
    {
        var s = new Page(maxBytes);
        s.Line(r.ErrorCount > 0 ? $"## ❌ {Count(r.ErrorCount, "error")} to fix" : "## ✅ The files can be used");
        List(s, "Errors", r.Errors);
        foreach (var f in r.Files)
        {
            s.Line($"<h3>{Encode(f.Path)}</h3>");
            if (f.File is { } l)
            {
                s.Line($"<p>{Encode(l.Name)} · {Encode(l.EnglishName)} · {f.Usable} of {EnglishTexts.All.Count} texts · authors: {Encode(l.Authors.Count == 0 ? "none" : string.Join(", ", l.Authors))}</p>");
            }

            List(s, "Errors", f.Errors);
            List(s, "Warnings", f.Warnings);
            Table(s, "Read these first: they ask before something is sent, changed or deleted", [.. f.Changes.Where(c => c.Safety)]);
            Table(s, "Other changes", [.. f.Changes.Where(c => !c.Safety)]);
            if (f.Missing.Count > 0)
            {
                s.Line($"<details><summary>{Count(f.Missing.Count, "text")} not translated</summary><p>{string.Join(", ", f.Missing.Select(Encode))}</p></details>");
            }
        }

        return s.End();
    }

    private static void List(Page s, string title, IReadOnlyList<string> lines)
    {
        if (lines.Count > 0)
        {
            s.Rows($"<p><b>{title}</b></p><ul>", [.. lines.Select(l => $"<li>{Encode(l)}</li>")], "</ul>");
        }
    }

    private static void Table(Page s, string title, IReadOnlyList<TextChange> changes)
    {
        if (changes.Count > 0)
        {
            s.Rows($"<p><b>{title} ({changes.Count})</b></p><table><tr><th>Text</th><th>English</th><th>Before</th><th>Now</th></tr>",
                [.. changes.Select(c => $"<tr><td><code>{Encode(c.Id)}</code></td><td>{Cell(c.English)}</td><td>{Cell(c.Before)}</td><td>{Cell(c.Now)}</td></tr>")], "</table>");
        }
    }

    private static string Cell(LanguageText? t) => t switch
    {
        null => "–",
        { Plural: true } => string.Join("<br>", t.Forms.Select(f => $"<i>{Encode(f.Key)}</i>: {Encode(f.Value)}")),
        _ => Encode(t.Form(PluralRules.Other))
    };

    private static string Count(int n, string what) => n == 1 ? $"1 {what}" : $"{n} {what}s";

    /// <summary>One line without markup: a blank line would end the HTML and start Markdown again.</summary>
    private static string Encode(string text) => WebUtility.HtmlEncode(text).Replace("\r", "", StringComparison.Ordinal).Replace("\n", "<br>", StringComparison.Ordinal);

    private sealed class Page(int max)
    {
        private const int Rest = 1000;   // kept for closing tags and the last line
        private readonly StringBuilder _text = new();
        private int _bytes, _left;

        public void Line(string line)
        {
            if (Fits(line))
            {
                _text.Append(line).Append("\n\n");
            }
        }

        public void Rows(string open, IReadOnlyList<string> rows, string close)
        {
            if (!Fits(open + close))
            {
                return;
            }

            _text.Append(open);
            foreach (var row in rows)
            {
                if (Fits(row))
                {
                    _text.Append(row);
                }
            }

            _text.Append(close).Append("\n\n");
        }

        public string End() => _left == 0 ? _text.ToString() : _text + $"**{_left} more lines did not fit here: they are in the full report, under Artifacts.**\n";

        /// <summary>Once one line does not fit, none after it is written, so the page has no holes.</summary>
        private bool Fits(string part)
        {
            var size = Encoding.UTF8.GetByteCount(part) + 2;
            if (_left > 0 || _bytes + size > max - Rest)
            {
                _left++;
                return false;
            }

            _bytes += size;
            return true;
        }
    }
}
