// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

namespace AiStackprint.Ui;

internal partial class ContextSection
{
    /// <summary>Previews AGENTS.md built from the loaded files; on confirm creates it, or replaces it after a backup (refused if it changed since the preview opened).</summary>
    private void Export(string project) => Fire.Forget(ExportAsync(project));

    private async Task ExportAsync(string project)
    {
        if (_last == null)
        {
            Toast.Show(T.Get("export.stillReading"), "info");
            return;
        }

        var (sources, text) = AgentsExport.Build(project, _last.Select(r => r.Report), DateTime.Today);
        if (text == null)
        {
            Toast.Show(T.Get("export.none"), "info");
            return;
        }

        var path = Path.Combine(project, "AGENTS.md");
        var exists = File.Exists(path);
        var stamp = exists ? ConfigEditor.StampOf(path) : null;
        var files = string.Join(", ", sources);
        var intro = exists ? T.Get("export.intro.replace", ("count", sources.Count), ("files", files)) : T.Get("export.intro", ("count", sources.Count), ("files", files));
        if (!await Dialogs.Preview(x.Owner, T.Get("export.title"), intro, text, exists ? T.Get("export.replace") : T.Get("export.save")))
        {
            return;
        }

        try
        {
            if (exists)
            {
                ConfigEditor.Save(path, text, stamp!, Note(project, sources.Count));
            }
            else
            {
                ConfigEditor.Create(path, text, Note(project, sources.Count));
            }

            Toast.Show(T.Get("export.saved"), "info");
            x.Rescan();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            Toast.Show(e is FileChangedException ? T.Get("export.changed") : T.Get("export.failed", ("error", e.Message)), "warning", 8);
        }
    }

    /// <summary>What the History page says about the export.</summary>
    private static ChangeNote Note(string project, int files) => new(Ctx.ProjectName(project), "AGENTS.md", "Export to AGENTS.md, from " + ReadableLog.Plural(files, "file"));
}
