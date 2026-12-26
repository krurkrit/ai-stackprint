// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text;

using AiStackprint.Languages;
using AiStackprint.Services;

using Xunit;

namespace Languages.Tests;

public class ReportTests
{
    private static CheckResult Result(params (string Id, string Text)[] texts)
    {
        var now = PullRequestCheckTests.Thai(texts);
        return PullRequestCheck.Run([new ChangedFile('A', "languages/th.json", "100644", now.Length, null, now)], "Somchai");
    }

    [Fact]
    public void Texts_that_ask_first_come_first_and_nothing_is_markup()
    {
        var page = Report.Write(Result(("projects.title", "<img src=x>\n\n# [a](b) | `c`"), ("language.remove.text", "ลบ")));
        Assert.True(page.IndexOf("language.remove.text", StringComparison.Ordinal) < page.IndexOf("projects.title", StringComparison.Ordinal));
        Assert.Contains("&lt;img src=x&gt;<br><br># [a](b) | `c`</td>", page, StringComparison.Ordinal);
        Assert.DoesNotContain("<img", page, StringComparison.Ordinal);
    }

    [Fact]
    public void A_name_of_a_file_cannot_be_markup_either() =>
        Assert.DoesNotContain("<b>x", Report.Write(PullRequestCheck.Run([new ChangedFile('A', "a\n\n<b>x", "100644", 1, null, null)], "a")), StringComparison.Ordinal);

    [Fact]
    public void A_long_report_is_cut_and_says_so()
    {
        var all = Result([.. EnglishTexts.All.Where(t => !t.Value.Text.Plural).Select(t => (t.Key, t.Value.Text.Form("other") + " ไทย"))]);
        const int max = 50_000;
        var page = Report.Write(all, max);
        Assert.InRange(Encoding.UTF8.GetByteCount(page), max / 2, max);
        Assert.Contains("more lines did not fit here", page, StringComparison.Ordinal);
        Assert.Contains("</table>", page, StringComparison.Ordinal);
        Assert.DoesNotContain("did not fit", Report.Write(all), StringComparison.Ordinal);
    }
}
