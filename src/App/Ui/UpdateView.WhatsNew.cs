// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;
using Avalonia.Media;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>What's new: the card on the first start after an update, the dialog with the whole release, and the switch.</summary>
internal static partial class UpdateView
{
    /// <summary>Called at every start: remembers the running version and, after an update, shows the card (once per version).</summary>
    public static void AfterUpdate(Ctx x) => AfterUpdate(x, UpdateCheck.Label);

    /// <summary>The same for a given running version (tests give one: a development checkout has none that counts as a release).</summary>
    internal static void AfterUpdate(Ctx x, string current)
    {
        var st = x.S.State;
        var last = st.LastRunVersion;
        var due = WhatsNew.Due(last, current, st.WhatsNew, st.WhatsNewShown, x.S.Settings.ShowWhatsNew);
        var wentBack = st.WentBackFrom is { } gone && gone != current && UpdateCheck.ParseTag(current) is { } now && UpdateCheck.ParseTag(gone) is { } was && now < was;
        var updated = last != current && UpdateCheck.ParseTag(last) is { } before && UpdateCheck.ParseTag(current) is { } after && after > before && !current.Contains('-', StringComparison.Ordinal);
        if (last != current || due || wentBack)
        {
            st.LastRunVersion = current;
            st.WhatsNewShown = due ? current : st.WhatsNewShown;
            st.JustUpdatedFrom = updated ? last : null;
            var left = st.WentBackFrom;   // read before it is cleared, for the card
            st.WentBackFrom = wentBack ? null : st.WentBackFrom;
            StateStore.Save(st);
            if (wentBack)
            {
                WentBackCard(x, current, left!);
            }
        }

        if (st.JustUpdatedFrom != null)
        {
            // a crash in the first two minutes after an update offers Go back (CrashNotice); after that the update counts as fine
            Avalonia.Threading.DispatcherTimer.RunOnce(() =>
            {
                st.JustUpdatedFrom = null;
                StateStore.Save(st);
            }, TimeSpan.FromMinutes(2));
        }

        if (due)
        {
            WhatsNewCard(x, st.WhatsNew!, last!);
        }
    }

    /// <summary>Keeps the notes of a newer release the check found, for the card after the update.</summary>
    private static void Remember(Ctx x, UpdateCheck.Release? newer)
    {
        if (WhatsNew.Keep(newer) is { } notes)
        {
            x.S.State.WhatsNew = notes;
            StateStore.Save(x.S.State);
        }
    }

    private static void WhatsNewCard(Ctx x, Models.StoredNotes n, string from)
    {
        var notes = ReleaseNotes.Parse(n.Markdown);
        var shown = notes.Highlights(3);
        var more = new List<string>();
        var rest = (notes.Groups.Count == 0 ? 0 : notes.Groups[0].Items.Count) - shown.Count;
        if (rest > 0)
        {
            more.Add(T.Get("whatsNew.more", ("number", rest), ("group", notes.Groups[0].Title.ToLowerInvariant())));
        }

        foreach (var g in notes.Groups.Skip(1))
        {
            more.Add($"{g.Items.Count} {g.Title.ToLowerInvariant()}");
        }

        var parts = new List<Control>
        {
            Head("sparkle", T.Get("whatsNew.updated", ("version", n.Version)), Accent),
            Txt(T.Get("whatsNew.from", ("version", from)), TextSize.Description, false, Muted)
        };
        parts.AddRange(shown.Select(s => Txt("• " + s, TextSize.Description).With(t => t.TextWrapping = TextWrapping.Wrap)));
        if (more.Count > 0)
        {
            parts.Add(Txt(T.Get("whatsNew.and", ("list", string.Join(", ", more))), TextSize.Description, false, Muted));
        }

        var body = Pin();
        parts.Add(Row(Btn(T.Get("whatsNew.see"), () =>
        {
            Toast.Unpin(_notice);
            ShowNotes(x, n.Version, n.Markdown);
        }, true, "sparkle"), Btn(T.Get("app.update.dismiss"), () => Toast.Unpin(_notice))));
        body.Content = Card(parts[0], [.. parts.Skip(1)]);
    }

    /// <summary>The release's notes in a dialog; a release with no notes saved opens its page instead.</summary>
    internal static void ShowNotes(Ctx x, string version, string? markdown)
    {
        var url = $"https://github.com/{UpdateCheck.Repo}/releases/tag/v{version}";
        var page = new UpdateCheck.Release(UpdateCheck.ParseTag(version) ?? UpdateCheck.Current, url);
        var notes = ReleaseNotes.Parse(markdown);
        if (notes.IsEmpty)
        {
            Open(x, page);
            return;
        }

        Fire.Forget(Dialogs.WhatsNew(x.Owner, version, notes, () => Open(x, page)));
    }

    /// <summary>"What's new in 0.8.1" beside a newer version found by Check now: its notes before you update (none: no button).</summary>
    private static Control WhatsNewButton(Ctx x, UpdateCheck.Release r) =>
        string.IsNullOrWhiteSpace(r.Notes) ? new Border() : Btn(T.Get("credits.whatsNew", ("version", r.Version)), () => ShowNotes(x, r.Version.ToString(), r.Notes), false, "sparkle");

    private static Control WhatsNewSwitch(Ctx x)
    {
        var sw = new ToggleSwitch { IsChecked = x.S.Settings.ShowWhatsNew };
        sw.IsCheckedChanged += (_, _) =>
        {
            x.S.Settings.ShowWhatsNew = sw.IsChecked == true;
            SettingsStore.Save(x.S.Settings);
        };
        return TraySettings.Labeled(sw, T.Get("whatsNew.show"), T.Get("whatsNew.show.note"));
    }
}
