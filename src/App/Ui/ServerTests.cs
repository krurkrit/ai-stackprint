// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Diagnostics;

using AiStackprint.Services;

using Avalonia.Threading;

namespace AiStackprint.Ui;

/// <summary>
/// The tests of MCP servers (Servers › List): each starts on a click, after a question every time. Results are kept until the app closes, by the
/// server's definition: one that changed in its file is not tested.
/// </summary>
internal sealed class ServerTests(Ctx x)
{
    private sealed record Going(Stopwatch Since, CancellationTokenSource Stop);

    private readonly Dictionary<string, ServerTestResult> _results = [];
    private readonly Dictionary<string, Going> _going = [];
    private DispatcherTimer? _clock;

    /// <summary>A test began or ended, or a second passed while one runs.</summary>
    public event Action? Changed;

    /// <summary>Runs a test; tests put their own in place.</summary>
    internal Func<ServerDefinition, CancellationToken, Task<ServerTestResult>> Run { get; set; } = (d, ct) => Task.Run(() => ServerTest.Run(d, ct), ct);

    private static string Key(McpServer s) => string.Join('\n', s.File, s.Project, s.Name, s.Fingerprint);

    public ServerTestResult? Result(McpServer s) => _results.GetValueOrDefault(Key(s));

    /// <summary>How long its test runs; null when none does.</summary>
    public TimeSpan? Running(McpServer s) => _going.TryGetValue(Key(s), out var g) ? g.Since.Elapsed : null;

    public void Stop(McpServer s)
    {
        if (_going.TryGetValue(Key(s), out var g))
        {
            g.Stop.Cancel();
        }
    }

    /// <summary>Asks, then tests. What cannot be started (a variable that is not set) is a result at once, without a question.</summary>
    public async Task Start(McpServer s)
    {
        var key = Key(s);
        if (_going.ContainsKey(key))
        {
            return;
        }

        ServerDefinition d;
        try
        {
            d = ServerDefinition.Read(s, x.S.Items.Find(i => i.Kind == "Plugin" && i.Name == s.Plugin && s.Apps.Contains(i.App))?.Path);
        }
        catch (SaidException e)
        {
            _results[key] = new(ServerTestResult.Outcome.NotStarted, 0, e.Said);
            Changed?.Invoke();
            return;
        }

        if (!await Dialogs.AskServerTest(x, s, d) || _going.ContainsKey(key))
        {
            return;
        }

        using var stop = new CancellationTokenSource();
        _going[key] = new(Stopwatch.StartNew(), stop);
        Tick(true);
        try
        {
            _results[key] = await Run(d, stop.Token);
        }
        catch (OperationCanceledException) { }   // Stop: the last result stays
        finally
        {
            _going.Remove(key);
            Tick(_going.Count > 0);
        }
    }

    /// <summary>What a passing second does; tests, where no timer runs, call it.</summary>
    internal void Refresh() => Changed?.Invoke();

    private void Tick(bool on)
    {
        if (_clock == null)
        {
            _clock = new() { Interval = TimeSpan.FromSeconds(1) };
            _clock.Tick += (_, _) => Refresh();
        }

        _clock.IsEnabled = on;
        Changed?.Invoke();
    }
}
