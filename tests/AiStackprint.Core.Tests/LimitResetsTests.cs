// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

/// <summary>The limit resets Codex lists, and the pace that uses each one before it expires.</summary>
public sealed class LimitResetsTests
{
    // made-up list in the shape Codex answers with (ids and plan flags changed)
    private const string _list = """
        {
          "credits": [
            { "id": "c-1", "reset_type": "codex_rate_limits", "is_supported_by_plan": true, "status": "available", "granted_at": "2026-11-12T22:30:31Z", "expires_at": "2026-12-12T22:30:31Z", "redeemed_at": null, "title": "Full reset (Weekly + 5 hr)" },
            { "id": "c-2", "is_supported_by_plan": true, "status": "available", "granted_at": "2026-11-26T06:07:45Z", "expires_at": "2026-12-26T06:07:45Z" },
            { "id": "c-3", "is_supported_by_plan": true, "status": "redeemed", "expires_at": "2026-12-20T00:00:00Z", "redeemed_at": "2026-12-01T00:00:00Z" },
            { "id": "c-4", "is_supported_by_plan": true, "status": "available", "expires_at": "2026-12-02T00:00:00Z" },
            { "id": "c-5", "is_supported_by_plan": false, "status": "available", "expires_at": "2026-12-30T00:00:00Z" },
            { "id": "c-6", "status": "available" }
          ],
          "available_count": 2, "total_earned_count": 9
        }
        """;

    private static readonly DateTime _now = new(2026, 12, 3, 8, 0, 0, DateTimeKind.Local);

    [Fact]
    public void The_list_keeps_the_resets_that_can_still_be_used_soonest_first()
    {
        var resets = CodexLimits.ParseResets(_list, _now);
        Assert.Equal(2, resets.Count);
        Assert.Equal(new DateTimeOffset(2026, 12, 12, 22, 30, 31, TimeSpan.Zero).LocalDateTime, resets[0].ExpiresAt);
        Assert.Equal("Full reset (Weekly + 5 hr)", resets[0].Title);
        Assert.Equal(new DateTimeOffset(2026, 11, 12, 22, 30, 31, TimeSpan.Zero).LocalDateTime, resets[0].GrantedAt);
        Assert.Equal("Limit reset", resets[1].Title);   // no title given
        Assert.Equal(new DateTimeOffset(2026, 12, 26, 6, 7, 45, TimeSpan.Zero).LocalDateTime, resets[1].ExpiresAt);
    }

    [Fact]
    public void An_answer_without_a_list_gives_no_resets_and_bad_json_throws()
    {
        Assert.Empty(CodexLimits.ParseResets("""{ "available_count": 0 }""", _now));
        Assert.Empty(CodexLimits.ParseResets("""{ "credits": [] }""", _now));
        Assert.Empty(CodexLimits.ParseResets("""{ "credits": {} }""", _now));
        Assert.ThrowsAny<System.Text.Json.JsonException>(() => CodexLimits.ParseResets("not json", _now));
    }

    [Fact]
    public async Task Codex_asks_for_the_list_with_one_get_and_never_redeems()
    {
        var http = new StubHandler(_ => StubHandler.Json(_list.Replace("2026-12-12T", "2099-12-12T").Replace("2026-12-26T", "2099-12-26T")));   // Resets drops what expired by the real clock
        var c = new Credential("tok", null, "auth.json", "Plus", new Dictionary<string, string> { ["account"] = "acc-1" });
        var resets = await new CodexLimits().Resets(new HttpClient(http), c, TestContext.Current.CancellationToken);
        Assert.Equal(2, resets!.Count);
        var req = http.Requests.Single();
        Assert.Equal(HttpMethod.Get, req.Method);
        Assert.Equal("https://chatgpt.com/backend-api/wham/rate-limit-reset-credits", req.RequestUri!.ToString());   // not .../consume
        Assert.Equal("acc-1", req.Headers.GetValues("ChatGPT-Account-Id").Single());
        Assert.Equal("", http.Bodies.Single());
        Assert.Equal("the list of your limit resets (their expiry dates)", new CodexLimits().AlsoAsks!.English);
    }

    [Fact]
    public async Task Other_providers_have_no_reset_list()
    {
        var http = new StubHandler(_ => throw new InvalidOperationException("no call expected"));
        var c = new Credential("tok", null, "x", null);
        foreach (var p in LimitProviders.All.Where(p => p is not CodexLimits))
        {
            Assert.Null(await p.Resets(new HttpClient(http), c, TestContext.Current.CancellationToken));
            Assert.Null(p.AlsoAsks);
        }

        Assert.Empty(http.Requests);
    }

    [Fact]
    public async Task A_failed_reset_call_keeps_the_last_list_and_leaves_the_rest_alone()
    {
        var c = new Credential("tok", null, "auth.json", null);
        IReadOnlyList<LimitReset> last = [new(_now.AddDays(5), null, "Reset")];
        foreach (var code in new[] { System.Net.HttpStatusCode.Unauthorized, System.Net.HttpStatusCode.TooManyRequests, System.Net.HttpStatusCode.InternalServerError })
        {
            var down = new Failing(new LimitHttpException(code, null));
            Assert.Same(last, await LimitsService.ReadResets(down, c, last));
        }

        Assert.Same(last, await LimitsService.ReadResets(new Failing(new FormatException("bad")), c, last));
        Assert.Null(await LimitsService.ReadResets(new Failing(new HttpRequestException("offline")), c, null));
        Assert.Same(last, await LimitsService.ReadResets(new Quiet(), c, last));   // a provider with no list: nothing changes
        var fresh = await LimitsService.ReadResets(new Failing(null), c, last);
        Assert.Empty(fresh!);   // an empty list is an answer: the resets were used or expired
    }

    private sealed class Failing(Exception? error) : Stub
    {
        public override Task<IReadOnlyList<LimitReset>?> Resets(HttpClient http, Credential c, CancellationToken ct) =>
            error == null ? Task.FromResult<IReadOnlyList<LimitReset>?>([]) : Task.FromException<IReadOnlyList<LimitReset>?>(error);
    }

    private sealed class Quiet : Stub;

    private abstract class Stub : ILimitProvider
    {
        public string Id => "stub";
        public string Host => "example.test";
        public Credential? Credential(string home) => null;
        public Task<LimitSnapshot> Fetch(HttpClient http, Credential c, CancellationToken ct) => throw new NotSupportedException();
        public virtual Task<IReadOnlyList<LimitReset>?> Resets(HttpClient http, Credential c, CancellationToken ct) => Task.FromResult<IReadOnlyList<LimitReset>?>(null);
    }

    // the real dates, as local times: the week starts Wed 2 Dec 11:31 and ends Wed 9 Dec 11:31, now is Thu 3 Dec 15:00
    private static readonly DateTime _start = new(2026, 12, 2, 11, 31, 0, DateTimeKind.Local), _end = _start.AddDays(7), _at = new(2026, 12, 3, 15, 0, 0, DateTimeKind.Local);

    [Fact]
    public void A_reset_in_a_later_week_is_paced_from_the_weekly_reset_before_it()
    {
        var one = new LimitReset(new(2026, 12, 13, 5, 30, 0, DateTimeKind.Local), null, "r1");
        var two = new LimitReset(new(2026, 12, 26, 13, 7, 0, DateTimeKind.Local), null, "r2");
        var lines = ResetPlan.Compute([two, one], _start, _end, 15, _at);
        Assert.Equal([one, two], lines.Select(l => l.Reset));   // soonest first
        Assert.Equal(_end, lines[0].From);                       // Wed 9 Dec 11:31
        Assert.False(lines[0].InThisWindow);
        Assert.Equal(100 / 3.75, lines[0].PerDay, 1);            // 3 d 18 h
        Assert.Equal(_end.AddDays(14), lines[1].From);           // Wed 23 Dec 11:31, two weeks after
        Assert.Equal(100 / (3 + 1.6 / 24), lines[1].PerDay, 1);   // 3 d 1 h 36 min
    }

    [Fact]
    public void A_reset_that_expires_in_this_week_is_paced_from_now()
    {
        var soon = new LimitReset(_at.AddDays(2), null, "r");
        var line = ResetPlan.Compute([soon], _start, _end, 40, _at).Single();
        Assert.True(line.InThisWindow);
        Assert.Equal(_start, line.From);
        Assert.Equal(30, line.PerDay, 6);   // 60 % left over 2 days
        Assert.Equal(0, ResetPlan.Compute([soon], _start, _end, 100, _at).Single().PerDay);   // at the cap already: use it now
    }

    [Fact]
    public void An_expired_reset_has_no_line_and_a_reset_just_after_a_weekly_reset_is_not_infinite()
    {
        Assert.Empty(ResetPlan.Compute([new(_at.AddMinutes(-1), null, "gone")], _start, _end, 10, _at));
        Assert.Empty(ResetPlan.Compute([], _start, _end, 10, _at));
        Assert.Empty(ResetPlan.Compute([new(_at.AddDays(1), null, "x")], _end, _start, 10, _at));   // a window that ends before it starts
        var edge = ResetPlan.Compute([new(_end.AddMinutes(1), null, "x")], _start, _end, 10, _at).Single();
        Assert.Equal(2400, edge.PerDay, 6);   // 100 % in the least time worked over (an hour)
    }
}
