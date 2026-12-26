// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

internal partial class ContextSection
{
    private bool _byFile;   // "By file" pivot instead of one table per app

    /// <summary>One row per file, one column per app: how that app loads the file. Built from the reports already read.</summary>
    private Control Matrix(List<(AppDefinitionRef App, ContextReport Report)> reports)
    {
        var apps = reports.Where(r => r.Report.Files.Count > 0).ToList();
        var files = apps.SelectMany(r => r.Report.Files.Select(f => f.Path)).Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(ShortPath, StringComparer.OrdinalIgnoreCase).ToList();
        var rows = files.Select(p => new TableRow(
        [
            Txt(ShortPath(p), TextSize.Body, true).With(t => t.FontFamily = PathFont),
            .. apps.Select(a => a.Report.Files.FirstOrDefault(f => string.Equals(f.Path, p, StringComparison.OrdinalIgnoreCase)) is { } f
                ? Txt(Short(f.Load), TextSize.TableCell, false, f.Load == LoadWhen.Ignored ? Muted : Text)
                : Txt("", TextSize.TableCell))
        ]));
        var cols = new[] { new Col(T.Get("column.file"), "3*") }.Concat(apps.Select(a => new Col(a.App.Name, "1*", false, 90))).ToArray();
        return Table.Build(cols, rows);
    }

    private static string Short(LoadWhen w) => w switch
    {
        LoadWhen.Always => T.Get("context.short.launch"),
        LoadWhen.Imported => T.Get("context.short.import"),
        LoadWhen.OnDemand => T.Get("context.short.demand"),
        LoadWhen.Conditional => T.Get("context.short.matching"),
        LoadWhen.AgentDecides => T.Get("context.short.agent"),
        LoadWhen.Manual => T.Get("context.short.mention"),
        _ => T.Get("context.short.ignored")
    };
}
