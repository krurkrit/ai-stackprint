// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Net;
using System.Text;

namespace AiStackprint.Services;

/// <summary>
/// Reads the list of languages and downloads one, from <c>languages/</c> of this project on api.github.com. The list: on Check now, once a day when the user turned that on, and before each
/// download, so a language taken back since is not downloaded. A file: only when the user pressed Download or Update. It is asked for at the commit the list names and used only when its
/// hash is the list's. On any failure what is here stays; nothing about the user is sent.
/// </summary>
public static class LanguageUpdate
{
    private const string Folder = "languages/";
    private static readonly SemaphoreSlim _one = new(1, 1);   // two downloads at once would write the list at once

    /// <summary>The HTTP client this feature uses. Tests give it one that answers from a function, so no request leaves the machine.</summary>
    internal static HttpClient Http { get; set; } = new() { Timeout = TimeSpan.FromSeconds(30) };

    public static Uri ListUrl { get; } = Url("index.json", null);

    private static Uri Url(string file, string? commit) => new($"https://{UpdateCheck.Host}/repos/{UpdateCheck.Repo}/contents/{Folder}{file}{(commit == null ? "" : "?ref=" + commit)}");

    public static Task<LanguageResult> CheckAsync(LanguagePacks packs, string? etag) => CheckAsync(packs, etag, default);

    /// <summary>Reads the list; never throws for network or data problems.</summary>
    public static async Task<LanguageResult> CheckAsync(LanguagePacks packs, string? etag, CancellationToken ct)
    {
        await _one.WaitAsync(ct).ConfigureAwait(false);
        try { return (await ListAsync(packs, etag, ct).ConfigureAwait(false)).Result; }
        finally { _one.Release(); }
    }

    public static Task<LanguageResult> DownloadAsync(LanguagePacks packs, string id, string? etag) => DownloadAsync(packs, id, etag, default);

    /// <summary>Reads the list, then downloads the language when the version here is another; never throws for network or data problems.</summary>
    public static async Task<LanguageResult> DownloadAsync(LanguagePacks packs, string id, string? etag, CancellationToken ct)
    {
        await _one.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            var (read, list) = await ListAsync(packs, etag, ct).ConfigureAwait(false);
            if (list == null)
            {
                return read;
            }

            if (list.Languages.FirstOrDefault(l => l.Id == id) is not { } entry)
            {
                return read with { Ok = false, Error = Phrase.Of("language.download.gone") };
            }

            return !packs.Has(entry) && await FileAsync(packs, entry, ct).ConfigureAwait(false) is { } why ? read with { Ok = false, Error = why } : read;
        }
        finally { _one.Release(); }
    }

    private static async Task<(LanguageResult Result, LanguageList? List)> ListAsync(LanguagePacks packs, string? etag, CancellationToken ct)
    {
        var kept = packs.ReadList();
        var got = await AskAsync(ListUrl, kept == null ? null : etag, LanguageList.MaxBytes, ct).ConfigureAwait(false);   // only when the copy it describes is still there
        if (got.Error != null)
        {
            return (new(false, got.Error, false, null), null);
        }

        if (got.Body == null)
        {
            return (new(true, null, true, etag), kept);
        }

        var (list, why) = LanguageList.Read(Text(got.Body));
        why ??= Saved(() => packs.SaveList(got.Body));
        return why == null ? (new(true, null, true, got.Etag), list) : (new(false, why, false, null), null);
    }

    /// <summary>Downloads one file; why it was not used, or null.</summary>
    private static async Task<Phrase?> FileAsync(LanguagePacks packs, LanguageEntry entry, CancellationToken ct)
    {
        var got = await AskAsync(Url(entry.File, entry.Commit), null, LanguageFile.MaxBytes, ct).ConfigureAwait(false);
        if (got.Error != null)
        {
            return got.Error;
        }

        if (got.Body == null || LanguagePacks.Hash(got.Body) != entry.Sha256)
        {
            return Phrase.Of("language.download.damaged");
        }

        var (file, why) = LanguageFile.Read(Text(got.Body));
        return why ?? (file!.Locale != entry.Locale ? Phrase.Of("language.download.damaged") : Saved(() => packs.Save(entry, got.Body)));
    }

    private static string Text(byte[] body) => Encoding.UTF8.GetString(body);

    private static Phrase? Saved(Action save)
    {
        try
        {
            save();
            return null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return Phrase.Of("language.download.notStored", ("error", e.Message)); }
    }

    /// <summary>One request for a file as it is; no body and no error: not changed since <paramref name="etag"/>.</summary>
    private static async Task<(byte[]? Body, string? Etag, Phrase? Error)> AskAsync(Uri url, string? etag, int max, CancellationToken ct)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, url);
        req.Headers.UserAgent.ParseAdd("AiStackprint/" + UpdateCheck.Current);   // GitHub refuses requests without one
        req.Headers.Accept.ParseAdd("application/vnd.github.raw+json");          // the file itself, not its metadata
        if (etag != null)
        {
            req.Headers.TryAddWithoutValidation("If-None-Match", etag);
        }

        using var limit = CancellationTokenSource.CreateLinkedTokenSource(ct);
        limit.CancelAfter(Http.Timeout);   // the client's own limit ends with the headers; this one is for the body too
        try
        {
            using var res = await Http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, limit.Token).ConfigureAwait(false);
            if (res.StatusCode == HttpStatusCode.NotModified && etag != null)
            {
                return (null, etag, null);
            }

            if (!res.IsSuccessStatusCode)
            {
                return (null, null, Phrase.Of(res.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.TooManyRequests ? "update.host.limited" : "update.host.answered", ("host", "GitHub"), ("code", (int)res.StatusCode)));
            }

            var body = await ReadAsync(res.Content, max, limit.Token).ConfigureAwait(false);
            return body == null ? (null, null, Phrase.Of("update.host.tooLarge", ("host", "GitHub"))) : (body, res.Headers.ETag?.ToString(), null);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested) { return (null, null, Phrase.Of("app.update.late")); }
        catch (Exception e) when (e is HttpRequestException or IOException) { return (null, null, Phrase.Of("update.host.unreachable", ("host", "GitHub"), ("error", e.Message))); }
    }

    /// <summary>The body, or null when it is larger than <paramref name="max"/>: no more than that is read.</summary>
    private static async Task<byte[]?> ReadAsync(HttpContent content, int max, CancellationToken ct)
    {
        using var from = await content.ReadAsStreamAsync(ct).ConfigureAwait(false);
        using var to = new MemoryStream();
        var part = new byte[81920];
        for (int n; (n = await from.ReadAsync(part, ct).ConfigureAwait(false)) > 0;)
        {
            to.Write(part, 0, n);
            if (to.Length > max)
            {
                return null;
            }
        }

        return to.ToArray();
    }
}
