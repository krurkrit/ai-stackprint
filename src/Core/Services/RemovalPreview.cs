// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>The lines a removal from a JSON file changes, to show before it is confirmed: from the places edited, so what is shown is what happens.</summary>
public static class RemovalPreview
{
    /// <summary>A line to show. <paramref name="Number"/>: in the file as it is; null for a line as it will be.</summary>
    /// <param name="Kind">'-' goes, '+' comes in its place, ' ' stays.</param>
    public sealed record Line(int? Number, char Kind, string Text);

    private const int Before = 1, After = 2;   // lines shown around a change

    /// <param name="text">The file as it is.</param>
    /// <param name="steps">The removals, each from the text the one before it left.</param>
    /// <returns>What changes, with a line or two around it, secret-looking parts hidden; and how many lines shorter the file gets.</returns>
    public static (IReadOnlyList<Line> Lines, int Removed) Of(string text, IEnumerable<JsonTextEdit.Removal> steps)
    {
        var old = Split(text);
        var now = old.Select((t, i) => (Old: (int?)i, Text: t)).ToList();
        foreach (var r in steps)
        {
            var next = Split(r.Text);
            var stay = next[r.From..(r.To + 1 - (now.Count - next.Length))];   // a line that only changes: it loses its comma, or holds more
            now.RemoveRange(r.From, r.To - r.From + 1);
            now.InsertRange(r.From, stay.Select(t => ((int?)null, t)));
        }

        var all = new List<Line>();
        var changed = new List<Line>();
        var at = 0;
        void UpTo(int end)
        {
            for (; at < end; at++)
            {
                all.Add(new(at + 1, '-', ConfigJson.Mask(old[at])));
            }

            all.AddRange(changed);
            changed.Clear();
        }

        foreach (var (o, t) in now)
        {
            if (o is not { } i)
            {
                changed.Add(new(null, '+', ConfigJson.Mask(t)));
                continue;
            }

            UpTo(i);
            all.Add(new(i + 1, ' ', ConfigJson.Mask(t)));
            at++;
        }

        UpTo(old.Length);
        bool Near(int i) => Enumerable.Range(i - After, After + 1 + Before).Any(n => n >= 0 && n < all.Count && all[n].Kind != ' ');
        return ([.. all.Where((_, i) => Near(i))], old.Length - now.Count);
    }

    private static string[] Split(string text) => text.ReplaceLineEndings("\n").Split('\n');
}
