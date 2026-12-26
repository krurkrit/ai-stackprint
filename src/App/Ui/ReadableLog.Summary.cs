// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Layout;
using Avalonia.Media;
using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

internal partial class ReadableLog
{
    private static WrapPanel Summary(Session s, AgentsNav? nav)
    {
        var w = new WrapPanel();
        void Add(string t) => w.Children.Add(LogChip(t));
        if (s.Models.Count > 0)
        {
            Add(string.Join(", ", s.Models));
        }

        Add(T.Get("steps.prompts", ("count", s.Entries.Count(e => e.Role == "user"))));
        Add(T.Get("steps.toolCalls", ("count", s.Entries.Count(e => e.Role == "tool"))));
        if (s.Entries.Any(e => e.SubAgent))
        {
            Add(T.Get("steps.subAgentSteps", ("count", s.Entries.Count(e => e.SubAgent))));
        }

        if (s.AgentsBefore > 0)
        {
            Control chip = nav?.Earlier is { } earlier
                ? Btn(T.Get("steps.earlierShow", ("count", s.AgentsBefore)), earlier, false, "link_arrow").With(b => b.Margin = new Thickness(0, 0, Space.M, Space.M))
                : LogChip(T.Get("steps.earlier", ("count", s.AgentsBefore)));
            ToolTip.SetTip(chip, T.Get("steps.earlier.tip"));
            w.Children.Add(chip);
        }

        if (nav?.Back is { } back)
        {
            w.Children.Add(Btn(T.Get("steps.backToEnd"), back, false, "arrow_reset").With(b => b.Margin = new Thickness(0, 0, Space.M, Space.M)));
        }

        if (s.InputTokens + s.OutputTokens > 0)
        {
            Add(T.Get("steps.tokens", ("input", s.InputTokens), ("output", s.OutputTokens)));
        }

        if (SessionExport.TouchedFiles(s.Entries) is { Count: > 0 } files)
        {
            var chip = LogChip(T.Get("steps.filesChanged", ("count", files.Count)));
            ToolTip.SetTip(chip, string.Join("\n", files.Take(20)) + (files.Count > 20 ? "\n" + T.Get("dashboard.changes.more", ("number", files.Count - 20)) : ""));
            w.Children.Add(chip);
        }

        if (s.Entries.Where(e => e.Usage != null).Select(e => ModelCatalog.Cost(e.Usage!)).Where(c => c != null).Sum() is > 0 and var total)
        {
            Add(T.Get("steps.estimated", ("cost", StepMoney(total))));
        }

        if (s.Entries.Count(e => e.IsError) is > 0 and var failed)
        {
            w.Children.Add(Chip(T.Get("steps.failed", ("count", failed)), ErrorMark).With(c => c.Margin = new Thickness(0, 0, Space.M, Space.M)));
        }

        if (PeakContext(s) is { } peak)
        {
            Add(peak);
        }

        if (s.Start is { } a && s.End is { } b)
        {
            Add(T.Date(a, "date.sortable") + $" – {b:HH:mm} ("
                + ((b - a).TotalMinutes < 1 ? T.Get("time.span.seconds", ("seconds", (int)Math.Round((b - a).TotalSeconds))) : T.Get("time.span.minutes", ("minutes", (int)Math.Round((b - a).TotalMinutes)))) + ")");
        }

        return w;
    }

    /// <summary>"Peak context 312K of 1M (31%)": the largest request against the window the log states, else the model data's; null when unknown.</summary>
    internal static string? PeakContext(Session s)
    {
        if (s.PeakContext <= 0)
        {
            return null;
        }

        var window = s.ContextWindow > 0 ? s.ContextWindow : s.Models.Select(m => ModelCatalog.Info(m)?.ContextWindow ?? 0).DefaultIfEmpty(0).Max();
        return window > 0
            ? T.Get("steps.peakOf", ("tokens", UsageCard.Fmt(s.PeakContext)), ("window", UsageCard.Fmt(window)), ("percent", $"{100.0 * s.PeakContext / window:0}"))
            : T.Get("steps.peak", ("tokens", UsageCard.Fmt(s.PeakContext)));
    }

    /// <summary>Conversation text in the body font at the Code &amp; logs size (<paramref name="delta"/> px smaller or larger).</summary>
    private static TextBlock L(string s, bool bold = false, string key = Text, double delta = 0) =>
        new CopyableText
        {
            Text = s,
            FontSize = Theme.MonoSize + delta,
            FontWeight = bold ? Emphasis : Body,
            TextWrapping = TextWrapping.Wrap
        }.Themed(TextBlock.ForegroundProperty, key);

    private static Border LogChip(string s) =>
        new Border
        {
            CornerRadius = new CornerRadius(Radius.Pill),
            Padding = new Thickness(Space.L, Space.XS),
            Child = L(s, true),
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(0, 0, Space.M, Space.M)
        }
            .Themed(Border.BackgroundProperty, Subtle);

    public static string Plural(int n, string word) => $"{n:N0} {word}{(n == 1 ? "" : "s")}";

    private static Control Step(LogEntry e) => e.Role switch
    {
        _ when LineLogs.IsLevel(e.Role) => LogLine(e),
        "user" => Message("person", T.Get("step.you"), e, Selected, mine: true),
        "assistant" => Message("bot", T.Get("step.assistant"), e, Surface),
        "tool" => ToolCall(e),
        "result" => ResultCard(e),
        "thinking" => Folded(T.Get("step.thinking"), e.Text, null, markdown: true),
        _ => Folded(T.Get("step.context"), e.Text, null, markdown: true)
    };

    /// <param name="mine">Your own message: indented 20 px from the left; the assistant's keeps 20 px free on the right. Both read left to right.</param>
    private static Border Message(string icon, string who, LogEntry e, string bg, bool mine = false)
    {
        var time = L(e.Time?.ToString("HH:mm:ss") ?? "", false, Muted, -1).With(t => t.VerticalAlignment = VerticalAlignment.Center);
        var head = Row(Icon(icon, IconSize.S).Themed(TextElement.ForegroundProperty, Accent), L(who, true), time);
        var body = new StackPanel
        {
            Spacing = Space.S,
            Children = { head }
        };
        foreach (var part in ContextBlocks.Split(TextDecode.Strip(e.Text)))
        {
            if (part.Label != null)
            {
                body.Children.Add(Injected(part));
                continue;
            }
            foreach (var (text, lang) in Fences(part.Text))
            {
                body.Children.Add(lang == null ? MarkdownView.Render(text) : Code(text, lang));
            }
        }
        return new Border
        {
            CornerRadius = new CornerRadius(Radius.L),
            Padding = new Thickness(Space.L, Space.L),
            Child = body,
            Margin = mine ? new Thickness(Space.XXL, 0, 0, 0) : new Thickness(0, 0, Space.XXL, 0)
        }
            .Themed(Border.BackgroundProperty, bg);
    }
}
