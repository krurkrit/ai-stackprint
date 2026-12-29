// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Diagnostics;
using System.Text;

using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

/// <summary>A server's program under test: here a small script the test writes (batch on Windows, sh elsewhere).</summary>
public sealed class ServerTestTests : IDisposable
{
    private const string Hello = """{"jsonrpc":"2.0","id":1,"result":{"protocolVersion":"2025-06-18","capabilities":{"tools":{}}}}""";
    private const string List = """{"jsonrpc":"2.0","id":2,"result":{"tools":[{"name":"create_issue","description":"Create an issue","inputSchema":{"type":"object"}},{"name":"search","description":"Search"}]}}""";

    private readonly string _tmp = Directory.CreateTempSubdirectory("aiservertest-").FullName;

    public void Dispose() => Directory.Delete(_tmp, true);

    /// <summary>Lines of <c>read</c>, <c>say …</c>, <c>error …</c>, <c>wait</c> (a program of its own, for a minute) and <c>end n</c>.</summary>
    private ServerDefinition Program(params string[] steps)
    {
        var windows = OperatingSystem.IsWindows();
        var lines = steps.Select(s => (Step: s.Split(' ', 2)[0], Text: s.Contains(' ', StringComparison.Ordinal) ? s.Split(' ', 2)[1] : "")).Select(s => s.Step switch
        {
            "read" => windows ? "set /p x=" : "read x",
            "say" => windows ? "echo " + s.Text : $"echo '{s.Text}'",
            "error" => windows ? $"echo {s.Text} 1>&2" : $"echo {s.Text} >&2",
            "wait" => windows ? "ping -n 60 127.0.0.1 >nul" : "sleep 60",
            _ => "exit " + s.Text
        });
        var file = Path.Combine(_tmp, windows ? "server.cmd" : "server.sh");
        File.WriteAllText(file, (windows ? "@echo off\r\n" : "") + string.Join(windows ? "\r\n" : "\n", lines) + "\n", new UTF8Encoding(false));
        return new(windows ? [file] : ["sh", file], null, _tmp);
    }

    [Fact]
    public async Task A_program_that_lists_its_tools_works()
    {
        var r = await ServerTest.Run(Program("say starting up", "read", "say " + Hello, "read", "read", "say " + List, "read"), TimeSpan.FromSeconds(20), TestContext.Current.CancellationToken);

        Assert.Equal((ServerTestResult.Outcome.Works, null), (r.Is, r.Text?.English));
        Assert.Equal([new("create_issue", "Create an issue"), new("search", "Search")], r.Tools);
        Assert.InRange(r.Tokens, 10, 30);
    }

    [Fact]
    public async Task A_program_that_ends_says_its_code_and_last_output()
    {
        var r = await ServerTest.Run(Program("error the daemon is not running", "end 3"), TimeSpan.FromSeconds(20), TestContext.Current.CancellationToken);

        Assert.Equal((ServerTestResult.Outcome.NotStarted, "the daemon is not running"), (r.Is, r.Output));
        Assert.Contains("with code 3, before it answered", r.Text!.English, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_silent_program_is_stopped_when_the_time_is_over_with_what_it_started()
    {
        var before = Waiting();
        var watch = Stopwatch.StartNew();
        var r = await ServerTest.Run(Program("wait"), TimeSpan.FromSeconds(1), TestContext.Current.CancellationToken);

        Assert.Equal(ServerTestResult.Outcome.NoAnswer, r.Is);
        Assert.Contains("No answer in 1 second", r.Text!.English, StringComparison.Ordinal);
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(15), watch.Elapsed.ToString());
        SpinWait.SpinUntil(() => Waiting() <= before, 5000);
        Assert.True(Waiting() <= before, "the program it started still runs");

        static int Waiting() => Process.GetProcessesByName(OperatingSystem.IsWindows() ? "PING" : "sleep").Length;
    }

    [Fact]
    public async Task Stopped_by_the_user_it_has_no_result()
    {
        using var cts = new CancellationTokenSource(300);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => ServerTest.Run(Program("wait"), TimeSpan.FromSeconds(20), cts.Token));
    }

    [Fact]
    public async Task A_batch_file_gets_its_arguments_whole_and_runs_nothing_in_them()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "cmd.exe");
        var folder = Directory.CreateDirectory(Path.Combine(_tmp, "a folder")).FullName;
        var file = Path.Combine(folder, "server.cmd");
        await File.WriteAllTextAsync(file, "@echo off\r\necho %1 %2 1>&2\r\nexit 3\r\n", TestContext.Current.CancellationToken);
        async Task<ServerTestResult> With(params string[] arguments) => await ServerTest.Run(new([file, .. arguments], null, _tmp), TimeSpan.FromSeconds(20), TestContext.Current.CancellationToken);

        var r = await With("https://host/mcp?a=1&echo.>marker&b=2", "x|y^z");
        Assert.Equal("\"https://host/mcp?a=1&echo.>marker&b=2\" \"x|y^z\"", r.Output);
        Assert.Empty(Directory.GetFiles(_tmp, "marker*"));

        foreach (var unsafeOne in new[] { "a\"&echo.>marker&\"", "%PATH%", "a\nb" })
        {
            Assert.Contains("cannot safely hand", (await With(unsafeOne)).Text!.English, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task An_error_a_missing_program_and_a_missing_folder_say_so()
    {
        static async Task<string> Said(ServerDefinition d) => (await ServerTest.Run(d, TimeSpan.FromSeconds(20), TestContext.Current.CancellationToken)).Text!.English;

        Assert.Equal("The server answered with an error: no key", await Said(Program("read", """say {"jsonrpc":"2.0","id":1,"error":{"code":1,"message":"no key"}}""", "read")));
        Assert.Contains("aisp-no-such-program was not found", await Said(new(["aisp-no-such-program"], null, _tmp)), StringComparison.Ordinal);
        Assert.Contains("does not exist", await Said(new(["x"], null, Path.Combine(_tmp, "gone"))), StringComparison.Ordinal);
    }
}
