// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json;

namespace AiStackprint.Services;

/// <summary>
/// Takes one hook out of the settings or hooks file that names it (Health › Remove…): <see cref="Prepare"/> reads the file again at the click and finds the hook by its fingerprint,
/// <see cref="Apply"/> saves through <see cref="ConfigEditor"/> (backup first, refused if the file changed, a record for History). A group or event left empty goes with it;
/// the script it runs is not touched.
/// </summary>
public static class HookRemoval
{
    /// <summary>A line to show before the change. <paramref name="Number"/>: in the file as it is; null for a line as it will be.</summary>
    /// <param name="Kind">'-' goes, '+' comes in its place, ' ' stays.</param>
    public sealed record PreviewLine(int? Number, char Kind, string Text);

    /// <param name="NewText">The whole file without the hook.</param>
    /// <param name="Lines">What changes, with a line or two around it; secret-looking parts hidden.</param>
    /// <param name="Removed">How many lines shorter the file gets.</param>
    public sealed record Change(string Path, string NewText, ConfigEditor.Stamp Stamp, IReadOnlyList<PreviewLine> Lines, int Removed);

    /// <summary>
    /// Whether it can be offered: written in a file of the user's (not a plugin's or the organization's), and only once there, as a log names a hook by its event and command:
    /// of two that are the same it does not say which one ran.
    /// </summary>
    public static bool Offered(Hook hook, IEnumerable<Hook> all) =>
        Own(hook) && hook.Fingerprint != "" && all.Count(h => h.File == hook.File && h.Event == hook.Event && h.What == hook.What) == 1;

    /// <summary>In a settings or hooks file, not a plugin's.</summary>
    public static bool Own(Hook hook) => hook.Plugin == null && hook.Level != "System";

    /// <summary>The change, from the file as it is now; null when the hook is not there any more, or is there more than once.</summary>
    public static Change? Prepare(Hook hook)
    {
        if (!File.Exists(hook.File))
        {
            return null;
        }

        if (!ConfigEditor.CanEdit(hook.File))
        {
            throw new SaidException(Phrase.Of("health.fix.tooLarge", ("file", Path.GetFileName(hook.File))));
        }

        var (text, stamp) = ConfigEditor.Read(hook.File);
        using var doc = JsonDocument.Parse(text, ConfigJson.Jsonc);
        if (Find(doc.RootElement, hook) is not [var path])
        {
            return null;
        }

        var removal = JsonTextEdit.Remove(text, WithEmptyParents(doc.RootElement, path));
        var (lines, removed) = Preview(text, removal);
        return new(hook.File, removal.Text, stamp, lines, removed);
    }

    /// <summary>Saves it; returns the backup's path.</summary>
    public static string Apply(Change change, Hook hook, string app, string? backups = null) =>
        ConfigEditor.Save(change.Path, change.NewText, change.Stamp, new ChangeNote(app, Path.GetFileName(change.Path), $"{hook.EventLabel} hook removed (Health › Remove…)"), backups);

    /// <summary>The places (positions from the root on) of the entries that are this hook, read as <see cref="Hooks.Parse"/> reads them.</summary>
    private static List<int[]> Find(JsonElement root, Hook hook)
    {
        var found = new List<int[]>();
        if (root.ValueKind != JsonValueKind.Object)
        {
            return found;
        }

        var at = -1;
        JsonElement hooks = default;
        foreach (var (i, p) in root.EnumerateObject().Index().Where(p => p.Item.Name == "hooks"))
        {
            (at, hooks) = (i, p.Value);   // the last one wins, as in parsers
        }

        if (hooks.ValueKind == JsonValueKind.Object)
        {
            foreach (var (i, ev) in hooks.EnumerateObject().Index().Where(p => p.Item.Name == hook.Event))
            {
                Walk(ev.Value, [at, i], null);
            }
        }

        return found;

        void Walk(JsonElement e, int[] path, string? matcher)
        {
            if (e.ValueKind == JsonValueKind.Array)
            {
                foreach (var (i, x) in e.EnumerateArray().Index())
                {
                    Walk(x, [.. path, i], matcher);
                }
            }
            else if (e.ValueKind == JsonValueKind.Object)
            {
                matcher = ConfigJson.Str(e, "matcher") ?? matcher;
                if (matcher == hook.Matcher && Runs(e) && !e.TryGetProperty("hooks", out _) && Fingerprint.Text(e.GetRawText()) == hook.Fingerprint)
                {
                    found.Add(path);
                }

                foreach (var (i, p) in e.EnumerateObject().Index().Where(p => p.Item.Name == "hooks"))
                {
                    Walk(p.Value, [.. path, i], matcher);
                }
            }
        }
    }

    /// <summary>The entry, or the group or event that holds nothing else.</summary>
    private static int[] WithEmptyParents(JsonElement root, int[] path)
    {
        while (path.Length > 2)   // 2: the event itself; the "hooks" object stays
        {
            var parent = At(root, path[..^1]);
            if (parent.ValueKind == JsonValueKind.Array ? parent.GetArrayLength() > 1 : Runs(parent))
            {
                break;
            }

            path = path[..^1];
        }

        return path;
    }

    private static JsonElement At(JsonElement e, int[] path) =>
        path.Aggregate(e, (x, i) => x.ValueKind == JsonValueKind.Array ? x[i] : x.EnumerateObject().ElementAt(i).Value);

    private static bool Runs(JsonElement e) => e.ValueKind == JsonValueKind.Object && _runs.Any(k => e.TryGetProperty(k, out _));

    private static readonly string[] _runs = ["command", "bash", "powershell", "exec", "prompt"];

    private static (List<PreviewLine> Lines, int Removed) Preview(string text, JsonTextEdit.Removal r)
    {
        const int After = 2;
        string[] old = Split(text), now = Split(r.Text);
        var removed = old.Length - now.Length;
        var lines = new List<PreviewLine>();
        void Old(int i, char kind) => lines.Add(new(i + 1, kind, ConfigJson.Mask(old[i])));
        if (r.From > 0)
        {
            Old(r.From - 1, ' ');
        }

        for (var i = r.From; i <= r.To; i++)
        {
            Old(i, '-');
        }

        for (var i = r.From; i <= r.To - removed; i++)
        {
            lines.Add(new(null, '+', ConfigJson.Mask(now[i])));   // a line that only changes: it loses its comma, or its other hooks stay
        }

        for (var i = r.To + 1; i < Math.Min(old.Length, r.To + 1 + After); i++)
        {
            Old(i, ' ');
        }

        return (lines, removed);
    }

    private static string[] Split(string text) => text.ReplaceLineEndings("\n").Split('\n');
}
