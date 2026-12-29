// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Net;
using System.Text;

using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

/// <summary>A server at an address under test, with a made-up network.</summary>
public sealed class ServerAddressTests : IDisposable
{
    private readonly HttpClient _real = ServerAddress.Http;
    private readonly List<string> _asked = [];

    public void Dispose() => ServerAddress.Http = _real;

    private sealed class Net(Func<HttpRequestMessage, string, HttpResponseMessage> answer) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            answer(request, request.Content == null ? "" : await request.Content.ReadAsStringAsync(cancellationToken));
    }

    private static HttpResponseMessage Say(string text, string type = "application/json", HttpStatusCode code = HttpStatusCode.OK) => new(code) { Content = new StringContent(text, Encoding.UTF8, type) };

    private static string Answer(string body)
    {
        using var d = System.Text.Json.JsonDocument.Parse(body);
        var id = d.RootElement.TryGetProperty("id", out var i) ? i.GetInt32() : 0;
        var result = d.RootElement.GetProperty("method").GetString() == "initialize"
            ? """{"capabilities":{"tools":{}}}"""
            : """{"tools":[{"name":"tID"}]NEXT}""".Replace("ID", $"{id}", StringComparison.Ordinal).Replace("NEXT", id == 2 ? ",\"nextCursor\":\"p2\"" : "", StringComparison.Ordinal);
        return "{\"jsonrpc\":\"2.0\",\"id\":" + id + ",\"result\":" + result + "}";
    }

    private async Task<ServerTestResult> Run(Func<HttpRequestMessage, string, HttpResponseMessage> answer, string? key = null)
    {
        ServerAddress.Http = new HttpClient(new Net((q, body) =>
        {
            _asked.Add($"{q.Method} {q.RequestUri!.PathAndQuery} {(q.Headers.TryGetValues("Mcp-Session-Id", out var s) ? s.First() : "-")} {(q.Headers.TryGetValues("X-Key", out var k) ? k.First() : "-")}");
            return answer(q, body);
        }));
        var file = Path.GetTempFileName();
        var path = Path.ChangeExtension(file, ".json");
        try
        {
            File.Move(file, path);
            var headers = key == null ? "" : ", \"headers\": { \"X-Key\": \"" + key + "\" }";
            await File.WriteAllTextAsync(path, "{ \"mcpServers\": { \"a\": { \"url\": \"https://mcp.test/mcp\"" + headers + " } } }", TestContext.Current.CancellationToken);
            return await ServerTest.Run(ServerDefinition.Read(Assert.Single(McpServers.InFile(path)), null), TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task It_reads_every_page_of_tools_and_ends_its_session()
    {
        var r = await Run((q, body) =>
        {
            if (q.Method == HttpMethod.Delete || body.Contains("notifications/", StringComparison.Ordinal))
            {
                return new(HttpStatusCode.Accepted);
            }

            var a = body.Contains("initialize", StringComparison.Ordinal) ? Say(Answer(body)) : Say($": hi\n\nevent: message\ndata: {Answer(body)}\n\n", "text/event-stream");
            a.Headers.Add("Mcp-Session-Id", "s1");
            return a;
        }, "k-123456");

        Assert.Equal((ServerTestResult.Outcome.Works, null), (r.Is, r.Text?.English));
        Assert.Equal(["t2", "t3"], r.Tools.Select(t => t.Name));
        Assert.Equal(["POST /mcp - k-123456", "POST /mcp s1 k-123456", "POST /mcp s1 k-123456", "POST /mcp s1 k-123456", "DELETE /mcp s1 k-123456"], _asked);
    }

    [Fact]
    public async Task Later_questions_name_the_version_the_server_chose()
    {
        var versions = new List<string>();
        await Run((q, body) =>
        {
            versions.Add(q.Headers.TryGetValues("MCP-Protocol-Version", out var v) ? v.Single() : "-");
            return Say(Answer(body).Replace("{\"capabilities\"", "{\"protocolVersion\":\"2025-03-26\",\"capabilities\"", StringComparison.Ordinal));
        });

        Assert.Equal(["-", "2025-03-26", "2025-03-26", "2025-03-26"], versions);
    }

    [Fact]
    public async Task A_sign_in_ends_the_test()
    {
        var r = await Run((_, _) => new(HttpStatusCode.Unauthorized));

        Assert.Equal(ServerTestResult.Outcome.SignIn, r.Is);
        Assert.Single(_asked);
    }

    [Fact]
    public async Task Nothing_is_sent_to_another_host()
    {
        var r = await Run((_, _) => new(HttpStatusCode.TemporaryRedirect) { Headers = { Location = new("https://other.test/mcp") } }, "k-123456");

        Assert.Equal(ServerTestResult.Outcome.NotConnected, r.Is);
        Assert.Contains("another host, other.test", r.Text!.English, StringComparison.Ordinal);
        Assert.Single(_asked);
    }

    [Fact]
    public async Task A_redirect_on_the_same_host_is_followed()
    {
        var r = await Run((q, body) => q.RequestUri!.AbsolutePath == "/mcp" ? new(HttpStatusCode.PermanentRedirect) { Headers = { Location = new("/mcp/", UriKind.Relative) } } : Say(Answer(body)));

        Assert.Equal(ServerTestResult.Outcome.Works, r.Is);
    }

    [Fact]
    public async Task The_older_event_stream_works_too()
    {
        var pipe = new System.IO.Pipelines.Pipe();
        async Task Tell(string text) => await pipe.Writer.WriteAsync(Encoding.UTF8.GetBytes(text));
        var r = await Run((q, body) =>
        {
            if (q.Method == HttpMethod.Get)
            {
                _ = Tell("event: endpoint\ndata: /messages?s=1\n\n");
                var c = new StreamContent(pipe.Reader.AsStream());
                c.Headers.ContentType = new("text/event-stream");
                return new(HttpStatusCode.OK) { Content = c };
            }

            if (q.RequestUri!.AbsolutePath == "/mcp")
            {
                return new(HttpStatusCode.MethodNotAllowed);
            }

            if (!body.Contains("notifications/", StringComparison.Ordinal))
            {
                _ = Tell($"event: message\ndata: {Answer(body)}\n\n");
            }

            return new(HttpStatusCode.Accepted);
        });

        Assert.Equal((ServerTestResult.Outcome.Works, null), (r.Is, r.Text?.English));
        Assert.Equal(["POST /mcp - -", "GET /mcp - -", "POST /messages?s=1 - -"], _asked.Take(3));
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError, "x", "The server answered with HTTP status 500.")]
    [InlineData(HttpStatusCode.NotFound, "x", "The server answered with HTTP status 404.")]
    [InlineData(HttpStatusCode.OK, "<html>", "The answer is not one of an MCP server.")]
    [InlineData(HttpStatusCode.OK, """{"jsonrpc":"2.0","id":1,"error":{"message":"bad key k-123456"}}""", "The server answered with an error: bad key •••")]
    public async Task What_is_wrong_is_said_without_the_key(HttpStatusCode code, string text, string said)
    {
        var r = await Run((_, _) => Say(text, code: code), "k-123456");

        Assert.Equal((ServerTestResult.Outcome.NotConnected, said), (r.Is, r.Text!.English));
    }
}
