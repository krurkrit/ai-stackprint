// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Threading;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>Settings › Language: one list, one is picked and shows at once: English, the languages of this project (<c>.Packs</c>), then your own. Save a copy… makes a language of your own (<see cref="OwnLanguages"/>), opened by Edit (<see cref="LanguageEditor"/>).</summary>
internal static partial class LanguageSection
{
    public const string Page = "Settings:Language";

    public static Control Build(Ctx x)
    {
        var files = OwnLanguages.Mine.List();
        var set = x.S.Settings.Language;
        var packs = LanguagePacks.Mine.List();
        var current = packs.Any(p => p.Ready && p.Id == set) || files.Any(f => f.Language != null && Value(f.Id) == set) ? set : OwnLanguages.English;   // a file that is gone or broken: English shows
        var rows = new List<TableRow>
        {
            new([Pick(x, OwnLanguages.English, current, "English", null), Authors([LanguageFile.Contributors]), Txt(T.Get("language.withApp"), TextSize.TableCell, false, Muted),
                Btn(T.Get("language.copy"), () => Fire.Forget(CopyAsync(x)), false, "copy")]),
        };
        rows.AddRange(packs.Select(p => Pack(x, p, current)));
        rows.AddRange(files.Select(f => f.Language is { } own ? Own(x, f, own, current) : Broken(x, f)));
        var table = Table.Build([new Col(T.Get("settings.page.language"), "2*", Min: 200), new Col(T.Get("item.author"), "1.2*", Min: 120), Cols.Fixed(T.Get("language.updated"), Widths.ColVersion), new Col("", "2*", true)], rows);
        return Section("globe", T.Get("settings.page.language"), new StackPanel
        {
            Spacing = Space.L,
            Children = { table, Checks(x) }
        }, Btn(T.Get("language.add"), () => Fire.Forget(AddAsync(x)), false, "folder_open"));
    }

    internal static string Value(string id) => OwnLanguages.Prefix + id;

    /// <summary>Who translated it, on one line; names that do not fit run as a marquee (with Animations off they wrap).</summary>
    private static Control Authors(IReadOnlyList<string> names)
    {
        var all = string.Join(", ", names);
        TextBlock Line() => Txt(all, TextSize.TableCell).With(t => t.TextWrapping = Avalonia.Media.TextWrapping.NoWrap);
        Control shown = Motion.On ? new Marquee(Line) { VerticalAlignment = VerticalAlignment.Center } : Txt(all, TextSize.TableCell).With(t => t.TextWrapping = Avalonia.Media.TextWrapping.Wrap);
        if (all.Length > 0)
        {
            ToolTip.SetTip(shown, all);
        }

        return shown;
    }

    /// <summary>"ภาษาไทย - Thai"; once when both are the same.</summary>
    private static string Both(string name, string english) => name == english ? name : $"{name} - {english}";

    private static TableRow Own(Ctx x, OwnLanguageFile f, OwnLanguage own, string current)
    {
        var changed = own.ChangedCount;
        var about = own.Started ? T.Get("language.started", ("count", changed)) : own.Source.Name == own.Name ? T.Get("language.added", ("count", changed)) : T.Get("language.copied", ("name", own.Source.Name), ("count", changed));
        return new([Pick(x, Value(own.Id), current, own.Name, about, yours: true), Authors(own.File.Authors), Txt(TimeText.Of(f.Changed), TextSize.TableCell),
            Row(Btn(T.Get("language.edit"), () => x.Go($"{Page}:{own.Id}"), false, "edit"), Btn(T.Get("language.export"), () => Fire.Forget(ExportAsync(x, own)), false, "export"))]);
    }

    /// <summary>A file that cannot be read stays in the list with its reason: it can be opened and mended, or removed.</summary>
    private static TableRow Broken(Ctx x, OwnLanguageFile f) =>
        new([Name(f.Id, T.Said(f.Error), yours: true, WarningKey), new Border(), Txt(TimeText.Of(f.Changed), TextSize.TableCell),
            Row(Btn(T.Get("common.openFile"), () => Services.PathUtil.OpenFile(f.Path), false, "document_edit"), DangerBtn(T.Get("language.remove"), () => Fire.Forget(RemoveAsync(x, f.Id, f.Id, () => { })), "delete"))]);

    private static StackPanel Name(string name, string? about, bool yours = false, string aboutKey = Muted, bool newer = false)
    {
        var title = new WrapPanel { ItemSpacing = Space.M, Children = { Txt(name, TextSize.Body, true).With(t => t.VerticalAlignment = VerticalAlignment.Center) } };
        if (yours)
        {
            title.Children.Add(Chip(T.Get("language.yours")));
        }

        if (newer)
        {
            title.Children.Add(DotText(T.Get("language.newer"), Accent));
        }

        var lines = new StackPanel { Spacing = Space.XXS, VerticalAlignment = VerticalAlignment.Center, Children = { title } };
        if (about != null)
        {
            lines.Children.Add(Txt(about, TextSize.Description, false, aboutKey));
        }

        return lines;
    }

    private static RadioButton Pick(Ctx x, string value, string current, string name, string? about, bool yours = false, bool newer = false, string? shown = null)
    {
        var pick = new RadioButton { Content = Name(shown ?? name, about, yours, newer: newer), GroupName = "language", IsChecked = value == current, HorizontalAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Center };
        Avalonia.Automation.AutomationProperties.SetName(pick, name);
        pick.IsCheckedChanged += (_, _) =>
        {
            if (pick.IsChecked == true && x.S.Settings.Language != value)
            {
                Dispatcher.UIThread.Post(() => Use(x, value));   // after the group has unchecked the others: the page is built again, and its new choice would be unchecked with them
            }
        };
        return pick;
    }

    private static void Use(Ctx x, string value)
    {
        x.S.Settings.Language = value;
        SettingsStore.Save(x.S.Settings);
        x.Relanguage(false);
    }
}
