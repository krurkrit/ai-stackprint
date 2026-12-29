// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;

using static AiStackprint.Services.ServerTestResult;

namespace AiStackprint.Services;

/// <summary>
/// Tests one MCP server: starts its program or connects to its address, asks for the list of its tools, and ends it. No tool is called.
/// Only on the user's click and after a question; nothing here runs by itself.
/// </summary>
public static class ServerTest
{
    public const int Seconds = 30;
    internal const string Protocol = "2025-06-18";
    private const int MostPages = 50;   // a server that never ends its list

    public static Task<ServerTestResult> Run(ServerDefinition d, CancellationToken ct) => Run(d, TimeSpan.FromSeconds(Seconds), ct);

    /// <exception cref="OperationCanceledException">The user stopped it.</exception>
    public static async Task<ServerTestResult> Run(ServerDefinition d, TimeSpan limit, CancellationToken ct)
    {
        var watch = Stopwatch.StartNew();
        using var over = CancellationTokenSource.CreateLinkedTokenSource(ct);
        over.CancelAfter(limit);
        ServerProgram? program = null;
        ServerTestResult End(Outcome is_, Phrase text) => new(is_, watch.ElapsedMilliseconds, text) { Output = d.Hide(program?.Output ?? "") };
        try
        {
            program = d.Address == null ? ServerProgram.Start(d) : null;
            IServerLine line = program != null ? program : new ServerAddress(d);
            await using (line.ConfigureAwait(false))
            {
                var (tools, tokens) = await Tools(line, over.Token).ConfigureAwait(false);
                return new(Outcome.Works, watch.ElapsedMilliseconds, null) { Tools = [.. tools.Select(t => new ServerTool(d.Hide(t.Name), d.Hide(t.Description)))], Tokens = tokens };
            }
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return End(Outcome.NoAnswer, Phrase.Of(d.Address == null ? "serverTest.noAnswer.program" : "serverTest.noAnswer.address", ("count", (int)Math.Ceiling(limit.TotalSeconds))));
        }
        catch (ServerSignInException)
        {
            return End(Outcome.SignIn, Phrase.Of("serverTest.signIn"));
        }
        catch (ServerEndedException e)
        {
            return End(Outcome.NotStarted, e.Code is { } code ? Phrase.Of("serverTest.ended", ("time", UseTime.Text(watch.ElapsedMilliseconds)), ("code", code)) : Phrase.Of("serverTest.closed"));
        }
        catch (SaidException e)
        {
            return End(d.Address == null ? Outcome.NotStarted : Outcome.NotConnected, Hidden(e.Said));
        }
        catch (Exception e) when (e is IOException or System.ComponentModel.Win32Exception or HttpRequestException or JsonException or InvalidOperationException)
        {
            return End(d.Address == null ? Outcome.NotStarted : Outcome.NotConnected, Phrase.Raw(d.Hide(e.Message)));
        }

        // A server's own words can hold what it was given
        Phrase Hidden(Phrase p) => Phrase.Of(p.Id, [.. p.Values.Select(v => (v.Name, v.Value is string s ? d.Hide(s) : v.Value))]);
    }

    private static async Task<(List<ServerTool> Tools, int Tokens)> Tools(IServerLine line, CancellationToken ct)
    {
        var id = 0;
        async Task<JsonElement> Ask(string method, JsonObject parameters)
        {
            var message = new JsonObject { ["jsonrpc"] = "2.0", ["id"] = ++id, ["method"] = method, ["params"] = parameters }.ToJsonString();
            var answer = await line.Ask(id, message, ct).ConfigureAwait(false);
            if (answer.TryGetProperty("error", out var error))
            {
                throw new SaidException(Phrase.Of("serverTest.error", ("message", (error.ValueKind == JsonValueKind.Object ? ConfigJson.Str(error, "message") : null) ?? error.GetRawText())));
            }

            return answer.TryGetProperty("result", out var result) && result.ValueKind == JsonValueKind.Object ? result : throw new SaidException(Phrase.Of("serverTest.notServer"));
        }

        var hello = await Ask("initialize", new()
        {
            ["protocolVersion"] = Protocol,
            ["capabilities"] = new JsonObject(),
            ["clientInfo"] = new JsonObject { ["name"] = "ai-stackprint", ["version"] = UpdateCheck.Label }
        }).ConfigureAwait(false);
        await line.Tell(new JsonObject { ["jsonrpc"] = "2.0", ["method"] = "notifications/initialized" }.ToJsonString(), ct).ConfigureAwait(false);

        var tools = new List<ServerTool>();
        var letters = 0;
        if (hello.TryGetProperty("capabilities", out var can) && can.ValueKind == JsonValueKind.Object && !can.TryGetProperty("tools", out _))
        {
            return (tools, 0);   // it says it has none (only prompts or resources)
        }

        string? cursor = null;
        for (var page = 0; page < MostPages; page++)
        {
            var list = await Ask("tools/list", cursor == null ? [] : new() { ["cursor"] = cursor }).ConfigureAwait(false);
            if (list.TryGetProperty("tools", out var all) && all.ValueKind == JsonValueKind.Array)
            {
                foreach (var t in all.EnumerateArray().Where(t => t.ValueKind == JsonValueKind.Object))
                {
                    tools.Add(new(ConfigJson.Str(t, "name") ?? "", (ConfigJson.Str(t, "description") ?? "").Trim().Split('\n')[0].Trim()));
                    letters += new[] { "name", "description", "inputSchema" }.Sum(k => t.TryGetProperty(k, out var part) ? part.GetRawText().Length : 0);
                }
            }

            var next = ConfigJson.Str(list, "nextCursor");
            if (string.IsNullOrEmpty(next) || next == cursor)
            {
                break;
            }

            cursor = next;
        }

        return (tools, letters / 4);
    }
}
