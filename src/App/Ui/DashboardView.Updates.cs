// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.VisualTree;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// The Updates card, while the daily check of apps, plugins and skills is on: a bar per kind with updates (a click opens its page showing only them), the first five
/// (a click opens the app page, plugin or skill, where its Update button is), what cannot be checked and a source that failed; Check now in the header. A check
/// that runs keeps the last result on screen with a small spinner (<see cref="UpdateView.CheckItems"/> draws this card again, alone). Languages with an update have a line of their own,
/// also while that check is off.
/// </summary>
internal static partial class DashboardView
{
    internal const string UpdatesName = "dashboard-updates";
    private const int FirstUpdates = 5;

    private static Border? Updates(Ctx x)
    {
        var languages = Languages(x);
        if (!x.S.Settings.CheckItemUpdates)
        {
            return languages == null ? null : Section("arrow_circle_up", T.Get("filter.updates"), languages).With(b => b.Name = UpdatesName);
        }

        var r = x.S.Updates;
        var checking = x.S.CheckingUpdates;
        var now = IconBtn("arrow_sync", T.Get("update.checkNow"), () => Fire.Forget(UpdateView.CheckItems(x, x.S.Updates)));
        now.IsEnabled = !checking;
        Avalonia.Automation.AutomationProperties.SetName(now, T.Get("update.checkNow"));
        var note = Busy.Inline(checking, checking ? T.Get("common.checking") : r.CheckedUtc is { } t ? Checked(t) : T.Get("update.notCheckedYet")).With(n => n.VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center);   // on the line of Check now
        var body = new StackPanel { Spacing = Space.M };
        var available = UpdateSummary.Of(r, UpdateStatus.Available);
        if (r.CheckedUtc == null)
        {
            body.Children.Add(Txt(T.Get("dashboard.updates.intro"), TextSize.Description, false, Muted).With(t => t.TextWrapping = TextWrapping.Wrap));
        }
        else if (available.Count == 0)
        {
            body.Children.Add(Txt(T.Get("dashboard.updates.none"), TextSize.Description));
        }
        else
        {
            body.Children.Add(KindBars(x, available));
            body.Children.Add(Table.Build([new Col(T.Get("column.name"), "1.4*"), new Col(T.Get("filter.kind"), ".7*"), new Col(T.Get("column.version"), "1*")], available.Take(FirstUpdates).Select(u => UpdateRow(x, u))));
            if (UpdateNames.More(available, FirstUpdates) is { } more)
            {
                body.Children.Add(Txt(more, TextSize.Description, false, Muted));
            }
        }

        if (languages != null)
        {
            body.Children.Add(languages);
        }

        var unknown = UpdateSummary.Of(r, UpdateStatus.Unknown);
        if (UpdateNames.CannotCheck(unknown) is { } cannot)
        {
            body.Children.Add(Txt(cannot, TextSize.Description, false, Muted).With(c => ToolTip.SetTip(c, UpdateNames.Why(unknown))));
        }

        foreach (var failed in r.Sources.Values.Where(s => !s.Ok))
        {
            body.Children.Add(Failed(T.Get(failed.Message)));
        }

        return Section("arrow_circle_up", T.Get("filter.updates"), body, note, now).With(b => b.Name = UpdatesName);
    }

    /// <summary>The downloaded languages with an update, and the button to their page; null when there is none.</summary>
    private static DockPanel? Languages(Ctx x)
    {
        if (x.S.Languages.Updates is not { Count: > 0 } updates)
        {
            return null;
        }

        var open = IconBtn("open", T.Get("settings.page.language"), () => x.Go(LanguageSection.Page));
        DockPanel.SetDock(open, Dock.Right);
        return new DockPanel
        {
            Children =
            {
                open,
                Txt(T.Get("dashboard.updates.languages", ("count", updates.Count), ("names", string.Join(", ", updates.Select(l => l.Name)))), TextSize.Description).With(t =>
                {
                    t.TextWrapping = TextWrapping.Wrap;
                    t.VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center;
                })
            }
        };
    }

    /// <summary>A bar per kind with updates, colored by rank like the other bars; a click opens that page showing only them.</summary>
    private static StackPanel KindBars(Ctx x, List<UpdateItem> available)
    {
        var kinds = UpdateSummary.ByKind(available);
        var max = kinds.Max(k => k.Count);
        var keys = RankKeys([.. kinds.Select(k => (double)k.Count)]);
        var sp = new StackPanel { Spacing = Space.M };
        foreach (var ((kind, n), key) in kinds.Zip(keys))
        {
            var page = ItemNames.Kinds(kind);
            sp.Children.Add(Bar(Txt(page, TextSize.Badge, true), [(n, key)], n, max, () => x.BrowseUpdates(kind), T.Get("dashboard.updates.open", ("page", page), ("items", UpdateNames.Count(kind, n)))));
        }

        return sp;
    }

    /// <summary>One update: its name, kind and "1.2.0 → 1.3.0" (a cloned skill's commits, shortened); a click opens where its Update button is.</summary>
    private static TableRow UpdateRow(Ctx x, UpdateItem u)
    {
        string Short(string? v) => u.Kind == "Skill" ? GitRepo.Short(v) : v ?? "–";
        return new TableRow(
        [
            Txt(u.Name, TextSize.Body, true).With(t => t.TextTrimming = TextTrimming.CharacterEllipsis),
            Txt(ItemNames.Kind(u.Kind), TextSize.TableCell, false, Muted),
            Txt($"{Short(u.Installed)} → {Short(u.Latest)}", TextSize.TableCell, false, SuccessKey).With(t => t.TextWrapping = TextWrapping.Wrap)
        ], () => OpenUpdate(x, u));
    }

    /// <summary>The app's page, or the plugin or skill on its page with the panel showing it; nothing when the scan no longer has it.</summary>
    private static void OpenUpdate(Ctx x, UpdateItem u)
    {
        if (u.Kind == "App")
        {
            x.Go("App:" + u.App);
            return;
        }

        var item = x.S.Items.Where(i => u.Kind == "Plugin"
                ? i.Kind == "Plugin" && i.App == u.App && MarketplaceUpdates.KeyOf(i.Name, i.Scope, i.Project) == u.Id
                : i.Kind == "Skill" && i.Plugin == null && Path.GetDirectoryName(i.Path) == u.Id)   // a skill folder several apps read: the app the check named first
            .OrderBy(i => i.App != u.App).FirstOrDefault();
        if (item != null)
        {
            x.Open(item);
        }
    }

    /// <summary>A source that could not be asked (its last result stays): the warning sign and what it said, wrapped.</summary>
    private static Grid Failed(string message)
    {
        var line = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), ColumnSpacing = Space.S };
        line.Children.Add(Icon("warning", IconSize.XS).Themed(Avalonia.Controls.Documents.TextElement.ForegroundProperty, WarningMark).With(i => i.VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top));
        line.Children.Add(Txt(message, TextSize.Description, false, Muted).With(t =>
        {
            t.TextWrapping = TextWrapping.Wrap;
            Grid.SetColumn(t, 1);
        }));
        return line;
    }

    /// <summary>"Checked today 09:12", "Checked yesterday 18:40", "Checked 2026-12-17 09:12".</summary>
    private static string Checked(DateTime utc)
    {
        var at = utc.ToLocalTime();
        return at.Date == DateTime.Today ? T.Get("dashboard.updates.checkedToday", ("time", at.ToString("HH:mm")))
            : at.Date == DateTime.Today.AddDays(-1) ? T.Get("dashboard.updates.checkedYesterday", ("time", at.ToString("HH:mm")))
            : T.Get("dashboard.updates.checked", ("date", T.Date(at, "date.sortable")));
    }

    /// <summary>Draws the Updates card of a shown dashboard again, and nothing else (a check started or ended); false when the page has none to replace.</summary>
    public static bool ShowUpdates(Control page, Ctx x)
    {
        if (page.GetVisualDescendants().OfType<Border>().FirstOrDefault(b => b.Name == UpdatesName) is not { Parent: Panel panel } old)
        {
            return false;
        }

        var at = panel.Children.IndexOf(old);
        if (Updates(x) is { } card)
        {
            panel.Children[at] = card;
        }
        else
        {
            panel.Children.RemoveAt(at);
        }

        return true;
    }
}
