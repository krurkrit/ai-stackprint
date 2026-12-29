// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace AiStackprint.Services;

/// <summary>A server's program while it is tested: one JSON message per line in and out. It is started without a shell, and it and what it started are stopped at the end.</summary>
internal sealed class ServerProgram : IServerLine
{
    private const int Kept = 4000;   // characters of its last output
    private static readonly TimeSpan _toEnd = TimeSpan.FromSeconds(2);

    private readonly Process _process;
    private readonly StringBuilder _output = new();
    private readonly Task _errors;

    private readonly ServerDefinition _definition;

    private ServerProgram(Process p, ServerDefinition d)
    {
        _process = p;
        _definition = d;
        _errors = ReadErrors();
    }

    /// <summary>The last it wrote to its error output, and lines of its output that are no messages; the definition's values are hidden.</summary>
    public string Output
    {
        get
        {
            lock (_output)
            {
                return _output.ToString().Trim();
            }
        }
    }

    public static ServerProgram Start(ServerDefinition d)
    {
        if (!Directory.Exists(d.Folder))
        {
            throw new SaidException(Phrase.Of("serverTest.noFolder", ("folder", d.Folder)));
        }

        var utf8 = new UTF8Encoding(false);
        var program = Program(d.Command[0], d.Folder) ?? throw new SaidException(Phrase.Of("serverTest.notFound", ("command", d.Command[0])));
        var psi = new ProcessStartInfo(program)
        {
            WorkingDirectory = d.Folder,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardInputEncoding = utf8,
            StandardOutputEncoding = utf8,
            StandardErrorEncoding = utf8,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        if (OperatingSystem.IsWindows() && Path.GetExtension(program).ToUpperInvariant() is ".CMD" or ".BAT")
        {
            psi.Arguments = BatchArguments(d.Command, program);
        }
        else
        {
            foreach (var a in d.Command.Skip(1))
            {
                psi.ArgumentList.Add(a);
            }
        }

        foreach (var (name, value) in d.Environment)
        {
            psi.Environment[name] = value;
        }

        return new(Process.Start(psi)!, d);
    }

    /// <summary>
    /// Windows runs a batch file (npx.cmd) through cmd.exe, which reads &amp;, | and others in an argument as commands of their own: every argument is
    /// quoted, and what quotes do not make safe is refused.
    /// </summary>
    private static string BatchArguments(IReadOnlyList<string> command, string program)
    {
        var arguments = command.Skip(1).ToList();
        if (arguments.Append(program).Any(a => a.AsSpan().ContainsAny("\"\r\n") || a.Count(c => c == '%') > 1))
        {
            throw new SaidException(Phrase.Of("serverTest.unsafeArgument", ("command", command[0])));
        }

        // A backslash before the closing quote would take it into the argument
        return string.Join(' ', arguments.Select(a => "\"" + a + new string('\\', a.Length - a.TrimEnd('\\').Length) + "\""));
    }

    /// <summary>A name is looked up on PATH; a path is from the folder the program starts in.</summary>
    private static string? Program(string command, string folder) =>
        command.Contains('/') || command.Contains(Path.DirectorySeparatorChar)
            ? new[] { "", ".exe", ".cmd", ".bat" }.Take(OperatingSystem.IsWindows() ? 4 : 1).Select(e => Path.GetFullPath(command, folder) + e).FirstOrDefault(File.Exists)
            : PluginManager.Which(command);

    public async Task<JsonElement> Ask(int id, string message, CancellationToken ct)
    {
        await Write(message, ct).ConfigureAwait(false);
        while (true)
        {
            if (await _process.StandardOutput.ReadLineAsync(ct).AsTask().WaitAsync(ct).ConfigureAwait(false) is not { } line)
            {
                throw await Ended().ConfigureAwait(false);
            }

            if (ServerMessage.Read(line) is not { } m)
            {
                Keep(line);
                continue;
            }

            if (ServerMessage.IsAnswer(m, id))
            {
                return m;
            }

            if (ServerMessage.Reply(m) is { } reply)
            {
                await Write(reply, ct).ConfigureAwait(false);
            }
        }
    }

    public Task Tell(string message, CancellationToken ct) => Write(message, ct);

    private async Task Write(string message, CancellationToken ct)
    {
        try
        {
            await _process.StandardInput.WriteAsync((message + "\n").AsMemory(), ct).WaitAsync(ct).ConfigureAwait(false);
            await _process.StandardInput.FlushAsync(ct).WaitAsync(ct).ConfigureAwait(false);
        }
        catch (IOException)
        {
            throw await Ended().ConfigureAwait(false);   // it does not read any more
        }
    }

    private async Task<ServerEndedException> Ended()
    {
        var ended = await EndsIn(_toEnd).ConfigureAwait(false);
        if (ended)
        {
            await Task.WhenAny(_errors, Task.Delay(_toEnd)).ConfigureAwait(false);   // its last words
        }

        return new(ended ? _process.ExitCode : null);
    }

    private async Task<bool> EndsIn(TimeSpan time)
    {
        using var cts = new CancellationTokenSource(time);
        try
        {
            await _process.WaitForExitAsync(cts.Token).ConfigureAwait(false);
            return true;
        }
        catch (OperationCanceledException)
        {
            return _process.HasExited;
        }
    }

    private async Task ReadErrors()
    {
        try
        {
            while (await _process.StandardError.ReadLineAsync().ConfigureAwait(false) is { } line)
            {
                Keep(line);
            }
        }
        catch (Exception e) when (e is IOException or ObjectDisposedException or InvalidOperationException) { }   // it was stopped
    }

    private void Keep(string line)
    {
        line = _definition.Hide(line);   // before it is cut, which could leave half a key
        lock (_output)
        {
            _output.Append(line).Append('\n');
            if (_output.Length > Kept)
            {
                _output.Remove(0, _output.Length - Kept);
            }
        }
    }

    /// <summary>Its input is closed first, which is how a server is asked to end (a container ends with it); what still runs after two seconds is stopped.</summary>
    public async ValueTask DisposeAsync()
    {
        try
        {
            _process.StandardInput.Close();
        }
        catch (Exception e) when (e is IOException or InvalidOperationException) { }   // ended already, or a message was still on its way

        await EndsIn(_toEnd).ConfigureAwait(false);
        try
        {
            _process.Kill(entireProcessTree: true);
        }
        catch (Exception e) when (e is InvalidOperationException or System.ComponentModel.Win32Exception or AggregateException or NotSupportedException) { }   // ended by itself
        _process.Dispose();
    }
}
