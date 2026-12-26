// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;
using Avalonia.Platform.Storage;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

internal static partial class Dialogs
{
    /// <summary>What to export: parts and only changes or all values. Null on cancel.</summary>
    internal static Window ExportChoice(Action<(DataParts Parts, bool All)?> done)
    {
        Window? w = null;
        var parts = DataParts.All;
        var all = false;
        CheckBox Part(string label, DataParts p) => Check(label, true, on => parts = on ? parts | p : parts & ~p);
        var go = Btn(T.Get("transfer.export"), () =>
        {
            if (parts != DataParts.None)
            {
                done((parts, all));
                w!.Close(true);
            }
        }, true).With(b => b.IsDefault = true);
        var body = new StackPanel
        {
            Spacing = Space.L,
            Children =
            {
                Txt(T.Get("transfer.export.about"), TextSize.Description, false, Muted),
                new WrapPanel
                {
                    ItemSpacing = Space.XL,
                    Children = { Part(T.Get("settings.title"), DataParts.Settings), Part(T.Get("models.title"), DataParts.Models), Part(T.Get("apps.title"), DataParts.Apps), Part(T.Get("projects.title"), DataParts.Projects), Part(T.Get("settings.page.archive"), DataParts.Usage) }
                },
                Radios([(T.Get("transfer.changes"), "c"), (T.Get("transfer.allValues"), "a")], "c", v => all = v == "a"),
                Txt(T.Get("transfer.changes.about"), TextSize.Description, false, Muted),
            }
        };
        w = Shell(T.Get("transfer.export.short"), body, Btn(T.Get("common.cancel"), () =>
        {
            done(null);
            w!.Close(false);
        }).With(b => b.IsCancel = true), go);
        return w;
    }

    /// <summary>
    /// The import preview: every change, what is left out, and missing project folders to locate or skip. <paramref name="done"/> gets the chosen new
    /// folders (old path → new path) on Import, null on Cancel.
    /// </summary>
    internal static Window ImportPreview(ImportPlan plan, Action<Dictionary<string, string>?> done)
    {
        Window? w = null;
        var moved = new Dictionary<string, string>();
        var body = new StackPanel { Spacing = Space.L };
        body.Children.Add(Txt(plan.AllValues
            ? T.Get("transfer.import.all")
            : T.Get("transfer.import.changes"), TextSize.Description, false, Muted));
        if (plan.Changes.Count > 0)
        {
            var rows = plan.Changes.Select(c => new TableRow([Txt(PartName(c.Part), TextSize.TableCell, false, Muted), Txt(Label(c), TextSize.Body, true), Txt(c.Before is { } before ? T.Get(before) : "–", TextSize.TableCell, false, Muted), Txt(c.After is { } after ? T.Get(after) : "–", TextSize.TableCell)]));
            body.Children.Add(new ScrollViewer
            {
                MaxHeight = Heights.ViewerS,
                Content = Table.Build([new Col(T.Get("transfer.part"), ".8*"), new Col(T.Get("transfer.what"), "2*"), new Col(T.Get("transfer.now"), "1.2*"), new Col(T.Get("transfer.imported"), "1.2*")], rows),
            });
        }

        foreach (var missing in plan.MissingProjects)
        {
            var state = Txt(T.Get("transfer.skipped"), TextSize.Description, false, Muted);
            var locate = Btn(T.Get("transfer.locate"), async () =>
            {
                var r = await w!.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = T.Get("transfer.where", ("project", Ctx.ProjectName(missing))) });
                if (r.Count > 0 && r[0].TryGetLocalPath() is { } p)
                {
                    moved[missing] = p;
                    state.Text = "→ " + p;
                }
            }, false, "folder_open");
            body.Children.Add(Line("warning", WarningMark, Txt(T.Get("transfer.missing", ("path", missing)), TextSize.Description), locate, state));
        }

        foreach (var n in plan.Notes)
        {
            body.Children.Add(Line("info", Muted, Txt(T.Get(n), TextSize.Description, false, Muted)));
        }

        var go = Btn(T.Get("transfer.import.go"), () =>
        {
            done(moved);
            w!.Close(true);
        }, true);
        w = Shell(T.Get("transfer.import.short"), body, Btn(T.Get("common.cancel"), () =>
        {
            done(null);
            w!.Close(false);
        }).With(b => b.IsCancel = true), go);
        w.Width = OuterWidth(Widths.DialogL);
        return w;
    }

    /// <summary>The part of the file a change belongs to.</summary>
    private static string PartName(DataParts part) => part switch
    {
        DataParts.Settings => T.Get("settings.title"),
        DataParts.Models => T.Get("models.title"),
        DataParts.Apps => T.Get("apps.title"),
        DataParts.Projects => T.Get("projects.title"),
        _ => T.Get("settings.page.archive")
    };

    /// <summary>An icon, text that wraps in the space left, then any controls at the end.</summary>
    /// <summary>A change named as the app words it: "Check for updates", "claude-opus-5-5 · Input price"; apps, projects and usage keep their names.</summary>
    private static string Label(ImportChange c) => c.Part switch
    {
        DataParts.Settings => T.Get(ImportLabels.Setting(c.What)),
        DataParts.Models => T.Get(ImportLabels.ModelChange(c.What)),
        DataParts.Projects when c.What == DataImport.TagsRow => T.Get("settings.page.tags"),
        _ => c.What
    };

    private static Grid Line(string icon, string key, TextBlock text, params Control[] end)
    {
        var g = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("Auto,*" + string.Concat(end.Select(_ => ",Auto"))),
            ColumnSpacing = Space.M
        };
        g.Children.Add(Icon(icon, IconSize.S).Themed(Avalonia.Controls.Documents.TextElement.ForegroundProperty, key).With(i => i.VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center));
        text.VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center;
        Grid.SetColumn(text, 1);
        g.Children.Add(text);
        for (var i = 0; i < end.Length; i++)
        {
            end[i].VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center;
            Grid.SetColumn(end[i], i + 2);
            g.Children.Add(end[i]);
        }

        return g;
    }
}
