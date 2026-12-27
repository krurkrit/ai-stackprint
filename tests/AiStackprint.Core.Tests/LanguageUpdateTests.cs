// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Net;
using System.Net.Http.Headers;
using System.Text;

using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

/// <summary>The list of languages and the download of one, with the network replaced.</summary>
public sealed class LanguageUpdateTests : IDisposable
{
    private const string Thai = """{ "version": 1, "locale": "th", "name": "ภาษาไทย", "englishName": "Thai", "strings": { "projects.title": "โปรเจกต์" } }""";
    private const string Newer = """{ "version": 1, "locale": "th", "name": "ภาษาไทย", "englishName": "Thai", "strings": { "projects.title": "โครงการ", "language.edit": "แก้ไข" } }""";
    private static readonly string _commit = new('a', 40);
    private readonly string _dir = Directory.CreateTempSubdirectory("languages-").FullName;
    private readonly HttpClient _http = LanguageUpdate.Http;
    private readonly List<HttpRequestMessage> _asked = [];

    private string Here => Path.Combine(_dir, "languages", "th.json");
    private string ListFile => Path.Combine(_dir, "cache", "languages.json");
    private LanguagePacks Packs => new(Path.Combine(_dir, "languages"), ListFile, Path.Combine(_dir, "backups"), new LanguageList([]));

    public void Dispose()
    {
        LanguageUpdate.Http = _http;
        Directory.Delete(_dir, true);
    }

    private static string Entry(string file, string body, string locale = "th", string date = "2026-12-26", string? sha = null, string? commit = null) =>
        $$"""{ "file": "{{file}}", "locale": "{{locale}}", "name": "ภาษาไทย", "englishName": "Thai", "authors": ["Somchai", "AI Stackprint contributors"], "texts": 1, "size": 10, "date": "{{date}}", "commit": "{{commit ?? _commit}}", "sha256": "{{sha ?? LanguagePacks.Hash(Encoding.UTF8.GetBytes(body))}}" }""";

    private static string List(params string[] entries) => $$"""{ "version": 1, "languages": [{{string.Join(", ", entries)}}] }""";

    private sealed class Fake(Func<HttpRequestMessage, HttpResponseMessage> answer) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => Task.FromResult(answer(request));
    }

    /// <summary>GitHub has this list and this file.</summary>
    private void GitHub(string list, string file = "", HttpStatusCode code = HttpStatusCode.OK) => Answer(req =>
    {
        var isList = req.RequestUri!.AbsolutePath.EndsWith("index.json", StringComparison.Ordinal);
        if (isList && req.Headers.TryGetValues("If-None-Match", out var tag) && tag.Single() == "\"same\"")
        {
            return new(HttpStatusCode.NotModified);
        }

        var res = new HttpResponseMessage(isList ? HttpStatusCode.OK : code) { Content = new ByteArrayContent(Encoding.UTF8.GetBytes(isList ? list : file)) };
        res.Headers.ETag = new EntityTagHeaderValue("\"new\"");
        return res;
    });

    private void Answer(Func<HttpRequestMessage, HttpResponseMessage> answer) => LanguageUpdate.Http = new HttpClient(new Fake(req =>
    {
        _asked.Add(req);
        return answer(req);
    }));

    private Task<LanguageResult> Download(string? etag = null) => LanguageUpdate.DownloadAsync(Packs, "th", etag, TestContext.Current.CancellationToken);
    private Task<LanguageResult> Check(string? etag = null) => LanguageUpdate.CheckAsync(Packs, etag, TestContext.Current.CancellationToken);

    [Fact]
    public async Task A_download_reads_the_list_then_the_file_at_its_commit_and_keeps_its_bytes()
    {
        GitHub(List(Entry("th.json", Thai)), Thai);

        var r = await Download();

        Assert.True(r is { Ok: true, ListRead: true, Etag: "\"new\"" });
        Assert.Equal(["https://api.github.com/repos/krurkrit/ai-stackprint/contents/languages/index.json", "https://api.github.com/repos/krurkrit/ai-stackprint/contents/languages/th.json?ref=" + _commit], _asked.Select(a => a.RequestUri!.ToString()));
        Assert.All(_asked, a => Assert.Null(a.Headers.Authorization));
        Assert.Equal(Encoding.UTF8.GetBytes(Thai), await File.ReadAllBytesAsync(Here, TestContext.Current.CancellationToken));
        Assert.Equal("โปรเจกต์", Packs.Find("th")!.Strings["projects.title"].Form("other"));
        var pack = Assert.Single(Packs.List());
        Assert.True(pack is { Ready: true, Newer: false });
        Assert.Empty(Directory.GetFiles(_dir, "*.tmp", SearchOption.AllDirectories));
    }

    [Fact]
    public async Task A_check_shows_an_update_and_never_installs_it()
    {
        GitHub(List(Entry("th.json", Thai)), Thai);
        await Download();
        GitHub(List(Entry("th.json", Newer)), Newer);
        _asked.Clear();

        Assert.True((await Check()).Ok);

        Assert.Single(_asked);
        Assert.Equal(Thai, File.ReadAllText(Here));
        Assert.Equal("th", Assert.Single(Packs.Updates()).Id);

        Assert.True((await Download()).Ok);
        Assert.Equal(Newer, File.ReadAllText(Here));
        Assert.Empty(Packs.Updates());
    }

    [Fact]
    public async Task An_unchanged_list_is_not_read_again_and_a_language_that_is_here_is_not_downloaded_again()
    {
        GitHub(List(Entry("th.json", Thai)), Thai);
        await Download();
        _asked.Clear();

        var r = await Download("\"same\"");

        Assert.True(r is { Ok: true, ListRead: true, Etag: "\"same\"" });
        Assert.Single(_asked);

        File.Delete(ListFile);
        await Check("\"same\"");
        Assert.False(_asked[^1].Headers.Contains("If-None-Match"));   // the copy it describes is gone
        Assert.True(File.Exists(ListFile));
    }

    [Theory]
    [InlineData("changed", "The file from GitHub is damaged.")]
    [InlineData("large", "GitHub sent a larger reply than expected.")]
    [InlineData("missing", "GitHub answered 404.")]
    [InlineData("limited", "GitHub limits how often it is asked (403); try again in an hour.")]
    [InlineData("broken", "The file has no version.")]
    [InlineData("newer", "Needs a newer AI Stackprint.")]
    [InlineData("locale", "The file from GitHub is damaged.")]
    public async Task A_file_that_cannot_be_used_leaves_the_last_good_copy(string how, string why)
    {
        GitHub(List(Entry("th.json", Thai)), Thai);
        await Download();
        var (body, code) = how switch
        {
            "large" => (new string(' ', LanguageFile.MaxBytes + 1), HttpStatusCode.OK),
            "missing" => ("", HttpStatusCode.NotFound),
            "limited" => ("", HttpStatusCode.Forbidden),
            "broken" => ("{}", HttpStatusCode.OK),
            "newer" => (Newer.Replace("\"version\": 1", "\"version\": 2", StringComparison.Ordinal), HttpStatusCode.OK),
            "locale" => (Newer.Replace("\"th\"", "\"fr\"", StringComparison.Ordinal), HttpStatusCode.OK),
            _ => (Newer + " ", HttpStatusCode.OK)
        };
        GitHub(List(Entry("th.json", how == "changed" ? Newer : body)), body, code);

        var r = await Download();

        Assert.False(r.Ok);
        Assert.Equal(why, r.Error!.English);
        Assert.True(r.ListRead);
        Assert.Equal(Thai, File.ReadAllText(Here));
    }

    [Fact]
    public async Task Without_an_answer_everything_stays()
    {
        GitHub(List(Entry("th.json", Thai)), Thai);
        await Download();
        Answer(_ => throw new HttpRequestException("no such host"));
        var r = await Check();
        Assert.Equal((false, false, "Could not reach GitHub: no such host"), (r.Ok, r.ListRead, r.Error!.English));
        Answer(_ => throw new TaskCanceledException());
        Assert.Equal("GitHub did not answer in time.", (await Download()).Error!.English);
        Assert.True(Assert.Single(Packs.List()).Ready);
    }

    [Fact]
    public async Task A_body_that_never_ends_is_given_up()
    {
        LanguageUpdate.Http = new HttpClient(new Fake(_ => new(HttpStatusCode.OK) { Content = new StreamContent(new Stuck()) })) { Timeout = TimeSpan.FromMilliseconds(200) };
        Assert.Equal("GitHub did not answer in time.", (await Check()).Error!.English);
    }

    [Fact]
    public async Task A_language_taken_back_is_not_downloaded_but_the_copy_here_stays()
    {
        GitHub(List(Entry("th.json", Thai)), Thai);
        await Download();
        GitHub(List());

        Assert.Equal("It is no longer offered on GitHub.", (await Download()).Error!.English);

        var pack = Assert.Single(Packs.List());
        Assert.True(pack is { Ready: true, Newer: false, Offered: null });
    }

    [Fact]
    public async Task A_removed_language_goes_to_the_backups_folder()
    {
        GitHub(List(Entry("th.json", Thai)), Thai);
        await Download();
        var to = Packs.Remove("th", DateTime.Now);
        Assert.Equal(Thai, File.ReadAllText(to));
        Assert.False(Assert.Single(Packs.List()).Ready);
        Assert.Null(Packs.Find("th"));
    }

    [Theory]
    [InlineData("../th.json")]
    [InlineData("..\\\\th.json")]
    [InlineData("yours/th.json")]
    [InlineData("th.json?ref=x")]
    [InlineData("TH.json")]
    [InlineData("fr.json")]
    public void A_list_with_a_wrong_file_name_is_refused(string file) => Assert.Equal("The list of languages on GitHub is not in the expected form; the one you have is kept.", LanguageList.Read(List(Entry(file, Thai))).Error!.English);

    [Fact]
    public void A_list_is_refused_with_a_wrong_hash_or_commit_or_a_language_twice_and_when_it_is_newer()
    {
        Assert.Null(LanguageList.Read(List(Entry("th.json", Thai, sha: "12"))).List);
        Assert.Null(LanguageList.Read(List(Entry("th.json", Thai, commit: "main"))).List);
        Assert.Null(LanguageList.Read(List(Entry("th.json", Thai), Entry("th.json", Thai))).List);
        Assert.Null(LanguageList.Read("[").List);
        Assert.Equal(["Somchai", LanguageFile.Contributors], LanguageList.Read(List(Entry("th.json", Thai))).List!.Languages[0].Authors);
        Assert.Equal("Needs a newer AI Stackprint.", LanguageList.Read("""{ "version": 2 }""").Error!.English);
    }

    [Fact]
    public void A_language_this_app_has_no_rules_for_is_left_out_and_English_too()
    {
        var list = LanguageList.Read(List(Entry("th.json", Thai), Entry("ar.json", Thai, "ar"), Entry("en.json", Thai, "en"), Entry("th.formal.json", Thai))).List!;
        Assert.Equal(["th", "th.formal"], list.Languages.Select(l => l.Id));
    }

    [Fact]
    public void The_list_with_the_later_change_is_used()
    {
        static LanguageList Of(string date) => LanguageList.Read(List(Entry("th.json", Thai, date: date))).List!;
        var (old, same, late) = (Of("2026-12-01"), Of("2026-12-20"), Of("2026-12-20"));
        Assert.Same(late, LanguageList.Newer(old, late));
        Assert.Same(late, LanguageList.Newer(late, old));
        Assert.Same(same, LanguageList.Newer(late, same));
        Assert.Same(old, LanguageList.Newer(old, null));
    }

    [Fact]
    public void The_built_in_list_can_be_read() => Assert.Contains(LanguageList.BuiltIn.Languages, l => l.Id == "th");

    /// <summary>A setting is looked up among the files, so it never names one elsewhere.</summary>
    [Fact]
    public void A_setting_is_never_a_path()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Here)!);
        File.WriteAllText(Here, Thai);
        File.WriteAllText(Path.Combine(_dir, "th.json"), Thai);
        Assert.NotNull(Packs.Find("th"));
        Assert.Null(Packs.Find("../th"));
        Assert.Null(Packs.Find("en"));
    }

    /// <summary>A body that sends nothing and does not end.</summary>
    private sealed class Stuck : MemoryStream
    {
        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
            return 0;
        }
    }
}
