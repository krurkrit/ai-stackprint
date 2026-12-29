// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Net;
using System.Text;
using System.Text.Json;

namespace AiStackprint.Services;

/// <summary>
/// A server at an address while it is tested (MCP's "streamable HTTP", or its older event stream). The headers of the settings file go only to that
/// address's own host: a redirect or an endpoint elsewhere ends the test. No cookies.
/// </summary>
internal sealed class ServerAddress(ServerDefinition d) : IServerLine
{
    private const int MostRedirects = 3, MostBytes = 10 << 20;
    private const string SessionHeader = "Mcp-Session-Id", Events = "text/event-stream";

    /// <summary>Tests put their own in place.</summary>
    internal static HttpClient Http { get; set; } = new(new SocketsHttpHandler { AllowAutoRedirect = false, UseCookies = false }) { Timeout = Timeout.InfiniteTimeSpan };

    private Uri _to = d.Address!;
    private string? _session, _version;
    private bool _asked;
    private HttpResponseMessage? _stream;   // the older way: every answer comes here
    private ServerEvents? _events;

    public async Task<JsonElement> Ask(int id, string message, CancellationToken ct)
    {
        var answer = await Question(id, message, ct).ConfigureAwait(false);
        if (_version == null && answer.TryGetProperty("result", out var hello) && hello.ValueKind == JsonValueKind.Object)
        {
            _version = ConfigJson.Str(hello, "protocolVersion") ?? ServerTest.Protocol;   // the version both speak from here on
        }

        return answer;
    }

    private async Task<JsonElement> Question(int id, string message, CancellationToken ct)
    {
        if (d.Stream && _events == null)
        {
            await Open(ct).ConfigureAwait(false);
        }

        using var r = await Send(HttpMethod.Post, message, ct).ConfigureAwait(false);
        if (_events == null && !_asked && r.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.MethodNotAllowed or HttpStatusCode.BadRequest && await OpensStream(ct).ConfigureAwait(false))
        {
            return await Question(id, message, ct).ConfigureAwait(false);
        }

        Check(r);
        _asked = true;
        if (_events != null)
        {
            return await Answer(_events, id, ct).ConfigureAwait(false);
        }

        if (r.Headers.TryGetValues(SessionHeader, out var session))
        {
            _session = session.First();
        }

        var body = await r.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
        await using (body.ConfigureAwait(false))
        {
            if (r.Content.Headers.ContentType?.MediaType == Events)
            {
                using var events = new ServerEvents(body, MostBytes);
                return await Answer(events, id, ct).ConfigureAwait(false);
            }

            using var all = new LimitedReader(body, MostBytes);
            return ServerMessage.Read(await all.ReadToEnd(ct).ConfigureAwait(false)) is { } m && ServerMessage.IsAnswer(m, id) ? m : throw new SaidException(Phrase.Of("serverTest.notServer"));
        }
    }

    public async Task Tell(string message, CancellationToken ct)
    {
        using var r = await Send(HttpMethod.Post, message, ct).ConfigureAwait(false);
        Check(r);
    }

    private async Task<JsonElement> Answer(ServerEvents events, int id, CancellationToken ct)
    {
        while (await events.Next(ct).ConfigureAwait(false) is { } e)
        {
            if (ServerMessage.Read(e.Data) is not { } m)
            {
                continue;
            }

            if (ServerMessage.IsAnswer(m, id))
            {
                return m;
            }

            if (ServerMessage.Reply(m) is { } reply)
            {
                await Tell(reply, ct).ConfigureAwait(false);
            }
        }

        throw new SaidException(Phrase.Of("serverTest.closed"));
    }

    /// <summary>An address that refuses the question may be of the older kind.</summary>
    private async Task<bool> OpensStream(CancellationToken ct)
    {
        try
        {
            await Open(ct).ConfigureAwait(false);
            return true;
        }
        catch (Exception e) when (e is SaidException or HttpRequestException) { return false; }   // the first refusal is what the result says
    }

    private async Task Open(CancellationToken ct)
    {
        _stream = await Send(HttpMethod.Get, null, ct).ConfigureAwait(false);
        Check(_stream);
        if (_stream.Content.Headers.ContentType?.MediaType != Events)
        {
            throw new SaidException(Phrase.Of("serverTest.notServer"));
        }

        var events = new ServerEvents(await _stream.Content.ReadAsStreamAsync(ct).ConfigureAwait(false), MostBytes);
        while (await events.Next(ct).ConfigureAwait(false) is { } e)
        {
            if (e.Name == "endpoint" && Uri.TryCreate(_to, e.Data, out var to))
            {
                _to = SameHost(to);
                _events = events;
                return;
            }
        }

        throw new SaidException(Phrase.Of("serverTest.notServer"));
    }

    private async Task<HttpResponseMessage> Send(HttpMethod method, string? message, CancellationToken ct)
    {
        var redirects = 0;
        while (true)
        {
            using var q = new HttpRequestMessage(method, _to);
            q.Headers.TryAddWithoutValidation("Accept", method == HttpMethod.Get ? Events : "application/json, " + Events);
            q.Content = message == null ? null : new StringContent(message, Encoding.UTF8, "application/json");
            foreach (var (name, value) in d.Headers.Where(h => !h.Key.StartsWith("Content-", StringComparison.OrdinalIgnoreCase)))
            {
                q.Headers.Remove(name);
                q.Headers.TryAddWithoutValidation(name, value);
            }

            if (_session != null)
            {
                q.Headers.TryAddWithoutValidation(SessionHeader, _session);
            }

            if (_version != null)
            {
                q.Headers.TryAddWithoutValidation("MCP-Protocol-Version", _version);
            }

            var r = await Http.SendAsync(q, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
            if ((int)r.StatusCode is not (301 or 302 or 307 or 308) || r.Headers.Location is not { } location || redirects++ == MostRedirects)
            {
                return r;
            }

            r.Dispose();
            _to = SameHost(new Uri(_to, location));
        }
    }

    private Uri SameHost(Uri to) =>
        to.Scheme == d.Address!.Scheme && to.Authority.Equals(d.Address.Authority, StringComparison.OrdinalIgnoreCase) ? to : throw new SaidException(Phrase.Of("serverTest.otherHost", ("host", to.Authority)));

    private static void Check(HttpResponseMessage r)
    {
        if (r.StatusCode == HttpStatusCode.Unauthorized)
        {
            throw new ServerSignInException();
        }

        if (!r.IsSuccessStatusCode)
        {
            throw new SaidException(Phrase.Of("serverTest.status", ("code", (int)r.StatusCode)));
        }
    }

    /// <summary>Tells the server that its session is over; whether it hears it does not matter.</summary>
    public async ValueTask DisposeAsync()
    {
        _events?.Dispose();
        _stream?.Dispose();
        if (_session != null)
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(2));
            try
            {
                (await Send(HttpMethod.Delete, null, cts.Token).ConfigureAwait(false)).Dispose();
            }
            catch (Exception e) when (e is IOException or HttpRequestException or OperationCanceledException) { }
        }
    }
}
