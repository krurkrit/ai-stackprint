// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text;

using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

public sealed class Utf8LinesTests : IDisposable
{
    private readonly string _file = Path.GetTempFileName();

    public void Dispose() => File.Delete(_file);

    private List<string> Read(long max) => [.. LogReader.Utf8Lines(_file, max).Select(m => Encoding.UTF8.GetString(m.Span))];

    [Fact]
    public void Lines_drop_the_byte_order_mark_and_line_endings_and_keep_a_last_line_without_a_break()
    {
        File.WriteAllBytes(_file, [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes("one\r\ntwo\n\nthree ü")]);
        Assert.Equal(["one", "two", "", "three ü"], Read(long.MaxValue));
    }

    [Fact]
    public void A_tail_starts_at_a_whole_line_and_lines_longer_than_the_buffer_come_whole()
    {
        var big = new string('x', 100_000);
        File.WriteAllText(_file, "first\n" + big + "\nlast\n");
        Assert.Equal(["first", big, "last"], Read(long.MaxValue));
        Assert.Equal(["last"], Read(8));   // "x…x\nlast\n": the cut line is dropped
        Assert.Equal(LogReader.Lines(_file, 8), Read(8));
    }
}
