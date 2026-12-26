// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json;
using System.Text.Json.Nodes;

using AiStackprint.Models;
using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

/// <summary>Alert rules in settings.json: defaults not written, the old thresholds turned into rules, limits on load, active hours, the rule's sentence.</summary>
public sealed class AlertRuleSettingsTests : IDisposable
{
    private static readonly JsonSerializerOptions _json = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
    private readonly string _dir = Directory.CreateTempSubdirectory("alert-rules-").FullName;
    private string File => Path.Combine(_dir, "settings.json");

    public void Dispose() => Directory.Delete(_dir, true);

    private JsonObject Saved() => JsonNode.Parse(System.IO.File.ReadAllText(File))!.AsObject();

    [Fact]
    public void Default_rules_and_hours_are_not_written_and_a_change_writes_the_list()
    {
        var s = SettingsStore.Defaults();
        SettingsStore.Save(s, File);
        Assert.False(Saved().ContainsKey("alertRules"));
        Assert.False(Saved().ContainsKey("alertHours"));

        s.AlertRules[1].On = false;
        s.AlertHours.Mode = "not";
        SettingsStore.Save(s, File);
        Assert.Equal(5, Saved()["alertRules"]!.AsArray().Count);
        Assert.Equal("not", Saved()["alertHours"]!["mode"]!.GetValue<string>());
        var back = SettingsStore.Load(File);
        Assert.False(back.AlertRules[1].On);
        Assert.Equal("not", back.AlertHours.Mode);
        Assert.Equal("22:00", back.AlertHours.From);
    }

    [Fact]
    public void The_old_thresholds_become_the_default_rules_once()
    {
        System.IO.File.WriteAllText(File, """
            { "version": 1, "alertShortAt": [70], "alertEarlyHours": 0, "alertReset": false, "alertLeftHours": 10, "alertLeftPercent": 30 }
            """);
        var s = SettingsStore.Load(File);
        Assert.Equal([70.0], s.AlertRules.Single(r => r.Id == "short").If!.All![0].Above!);
        Assert.False(s.AlertRules.Single(r => r.Id == "early").On);
        Assert.False(s.AlertRules.Single(r => r.Id == "reset").On);
        Assert.True(s.AlertRules.Single(r => r.Id == "left").On);
        Assert.False(s.Extra?.ContainsKey("alertShortAt") ?? false);
        SettingsStore.Save(s, File);
        Assert.False(Saved().ContainsKey("alertLeftHours"));
        Assert.True(Saved().ContainsKey("alertRules"));
    }

    [Fact]
    public void Rules_out_of_their_limits_are_dropped_on_load()
    {
        static AlertNode Cond(string measure = "used") => new() { Measure = measure, Window = "long", Above = [50] };
        var deep = new AlertNode { All = [new() { Any = [new() { All = [new() { Any = [Cond()] }] }] }] };
        var rules = AlertRuleCheck.Clean(
        [
            new() { Id = "ok", If = new() { All = [Cond(), Cond("nope")] } },
            new() { Id = "unknown", If = Cond("nope") },
            new() { Id = "deep", If = deep },
            new() { Id = "many", If = new() { Any = [.. Enumerable.Range(0, 9).Select(_ => Cond())] } },
            new() { Id = "ok", Event = "resets" },
            new() { Id = "x", Event = "explodes" }
        ]);
        Assert.Equal(2, rules.Count);
        Assert.Equal("ok", rules[0].Id);
        Assert.Single(rules[0].If!.All!);   // the unknown measure left out
        Assert.StartsWith("r", rules[1].Id);   // a repeated id gets a new one
        Assert.Equal(20, AlertRuleCheck.Clean([.. Enumerable.Range(0, 25).Select(i => new AlertRule { Id = $"r{i}", Event = "resets" })]).Count);
    }

    [Fact]
    public void A_list_of_values_is_written_as_a_number_when_it_has_one()
    {
        var n = JsonSerializer.Deserialize<AlertNode>("""{ "measure": "used", "above": 6, "below": [1, 2] }""", _json)!;
        Assert.Equal([6.0], n.Above!);
        Assert.Equal([1.0, 2.0], n.Below!);
        var back = JsonSerializer.Serialize(n, _json);
        Assert.Contains("\"above\":6", back);
        Assert.Contains("\"below\":[1,2]", back);
    }

    [Theory]
    [InlineData("not", "2026-11-13 23:00", true)]
    [InlineData("not", "2026-11-13 07:59", true)]
    [InlineData("not", "2026-11-13 08:00", false)]
    [InlineData("not", "2026-11-13 12:00", false)]
    [InlineData("only", "2026-11-13 12:00", true)]
    [InlineData("only", "2026-11-13 23:00", false)]
    [InlineData("always", "2026-11-13 23:00", false)]
    public void Active_hours_may_run_past_midnight(string mode, string at, bool muted)
    {
        var h = new AlertHours { Mode = mode, From = "22:00", To = "08:00" };
        Assert.Equal(muted, h.Muted(DateTime.Parse(at, System.Globalization.CultureInfo.InvariantCulture)));
    }

    [Fact]
    public void Active_hours_count_the_day_a_period_starts()
    {
        var h = new AlertHours { Mode = "not", From = "22:00", To = "08:00", Days = [5] };   // Friday nights
        Assert.True(h.Muted(new DateTime(2026, 11, 13, 23, 0, 0, DateTimeKind.Local)));   // Friday 23:00
        Assert.True(h.Muted(new DateTime(2026, 11, 14, 3, 0, 0, DateTimeKind.Local)));    // Saturday 03:00, from Friday
        Assert.False(h.Muted(new DateTime(2026, 11, 14, 23, 0, 0, DateTimeKind.Local)));  // Saturday 23:00
        Assert.False(new AlertHours { Mode = "not", From = "bad", To = "08:00" }.Muted(new DateTime(2026, 11, 14, 3, 0, 0, DateTimeKind.Local)));
    }

    [Fact]
    public void A_rule_reads_back_as_a_sentence()
    {
        var d = SettingsStore.Defaults().AlertRules;
        Assert.Equal("When Short window used at least 80%, then 95% and Long window full before its reset by at least 1 h", AlertRuleText.Sentence(d[0]).English);
        Assert.Equal("When (Long window time passed at least 20%, then 50% and Long window forecast at its reset under 50%) or "
            + "(Long window full at the short-window pace, before its reset by under 2 h and Long window time to its reset at least 5 h)", AlertRuleText.Sentence(d[2]).English);
        Assert.Equal("When the long window resets", AlertRuleText.Sentence(d[3]).English);
        Assert.Contains("Long window over its pace and", AlertRuleText.Sentence(d[1]).English, StringComparison.Ordinal);   // 0 points over reads without the number
        Assert.Equal("not between 22:00 and 08:00, weekdays", AlertRuleText.Hours(new AlertHours { Mode = "not", Days = [1, 2, 3, 4, 5] }).English);
    }
}
