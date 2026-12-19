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
            Toast.Show("Still reading the instruction files", "info");
            return;
        }

        var (sources, text) = AgentsExport.Build(project, _last.Select(r => r.Report), DateTime.Today);
        if (text == null)
        {
            Toast.Show("No instruction files here to export", "info");
            return;
        }

        var path = Path.Combine(project, "AGENTS.md");
        var exists = File.Exists(path);
        var stamp = exists ? ConfigEditor.StampOf(path) : null;
        var intro = $"From {ReadableLog.Plural(sources.Count, "file")}: {string.Join(", ", sources)}. " + (exists ? "AGENTS.md exists: it is copied to the backups folder, then replaced." : "AGENTS.md does not exist yet.");
        if (!await Dialogs.Preview(x.Owner, "Export to AGENTS.md", intro, text, exists ? "Replace AGENTS.md (backup first)" : "Save AGENTS.md"))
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

            Toast.Show("AGENTS.md saved", "info");
            x.Rescan();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            Toast.Show(e is FileChangedException ? "AGENTS.md changed after the preview opened: nothing was written. Try again." : "Could not write AGENTS.md: " + e.Message, "warning", 8);
        }
    }

    /// <summary>What the History page says about the export.</summary>
    private static ChangeNote Note(string project, int files) => new(Ctx.ProjectName(project), "AGENTS.md", $"Export to AGENTS.md, from {ReadableLog.Plural(files, "file")}");
}
