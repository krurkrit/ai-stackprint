// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>The cells of a Usage tab's list, the same on every page: Last used, Trend and the count, and the values of its Used filter.</summary>
internal static class UseCells
{
    /// <summary>Values of the Used filter.</summary>
    internal const string Used = "Used", NotUsed = "Not used", NotKnown = "Not known";

    public static readonly string[] UsedOrder = [Used, NotUsed, NotKnown];

    public static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);

    /// <summary>The first day of the period chosen.</summary>
    public static DateOnly From(Ctx x) => UseCard.First(Today, x.S.State.UseDays);

    public static string UsedIn(UseHistory use, DateOnly from) => !use.Known ? NotKnown : use.Count(from) > 0 ? Used : NotUsed;

    public static Col LastCol(string head) => Cols.Fixed(head, Widths.ColType);

    /// <summary>Takes the room there is.</summary>
    public static Col TrendCol() => new(T.Get("uses.trend"), "3*", Min: Widths.ColType);

    /// <summary>When it was last used, or why that is not said. <c>Warn</c>: it was not, on any day counted.</summary>
    /// <param name="installed">The day it came on this computer; null: not known.</param>
    public static (string Text, bool Warn) LastUsed(UseHistory use, DateOnly? installed)
    {
        if (!use.Known)
        {
            return (T.Get("uses.notKnown"), false);
        }

        if (use.Last is { } last)
        {
            return (UseCard.Ago(last, Today), false);
        }

        return installed is { } day && day > Today.AddDays(-UseHistory.NewDays)
            ? (T.Get("uses.new"), false)
            : (T.Get("uses.notIn", ("count", Today.DayNumber - use.From!.Value.DayNumber + 1)), true);
    }

    /// <summary>Nothing is said while the logs are <paramref name="read"/> for the first time.</summary>
    public static Control Last(bool read, UseHistory use, DateOnly? installed)
    {
        if (!read)
        {
            return new Panel();
        }

        var (text, warn) = LastUsed(use, installed);
        return Txt(text, TextSize.TableCell, false, warn ? WarningKey : use.Known ? Text : Muted).With(t =>
        {
            t.TextWrapping = Avalonia.Media.TextWrapping.Wrap;
            ToolTip.SetTip(t, use.Last is { } last ? last.ToString("yyyy-MM-dd", null) : use.Known ? null : T.Get("uses.unknown.tip"));
        });
    }

    public static Control Trend(UseHistory use, DateOnly from) => use.Known ? new UseTrend(use.PerDay(from, Today)) : new Panel();

    public static Control Count(bool read, UseHistory use, DateOnly from) =>
        !read ? new Panel() : use.Known ? Txt(UseCard.Number(use.Count(from), use.Estimate), TextSize.TableCell) : None();

    public static TextBlock None() => Txt("–", TextSize.TableCell, false, Muted);

    /// <summary>The day a file or folder was made on this computer; null when it cannot be read.</summary>
    public static DateOnly? Installed(string? path)
    {
        try
        {
            return Directory.Exists(path) ? DateOnly.FromDateTime(Directory.GetCreationTime(path)) : File.Exists(path) ? DateOnly.FromDateTime(File.GetCreationTime(path)) : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>The names listed more than once: their rows also say where each is.</summary>
    public static HashSet<string> Shared(IEnumerable<string> names) =>
        names.GroupBy(n => n, StringComparer.OrdinalIgnoreCase).Where(g => g.Skip(1).Any()).Select(g => g.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);

    /// <summary>"Claude Code · web-shop", "Codex CLI · User".</summary>
    public static string Place(Ctx x, IEnumerable<string> apps, string? project, string level) =>
        string.Join(", ", apps.Select(x.AppName)) + " · " + (project is { } p ? Ctx.ProjectName(p) : Levels.Name(level));
}
