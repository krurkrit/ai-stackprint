// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json;

using AiStackprint.Services;

using Avalonia.Controls;
using Avalonia.Platform.Storage;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>Settings › Export and import (<see cref="DataExport"/>, <see cref="DataImport"/>): a file of your settings, models, apps, projects and usage archive.</summary>
internal static class TransferSection
{
    public static Control Build(Ctx x) =>
        Section("arrow_swap", T.Get("settings.page.transfer"), new StackPanel
        {
            Spacing = Space.L,
            Children =
            {
                Txt(T.Get("transfer.about"), TextSize.Description, false, Muted),
                Row(Btn(T.Get("transfer.export"), () => Export(x), false, "export"), Btn(T.Get("transfer.import"), () => Import(x), false, "folder_open")),
            }
        });

    private static void Export(Ctx x) => Fire.Forget(ExportAsync(x));

    private static async Task ExportAsync(Ctx x)
    {
        (DataParts Parts, bool All)? choice = null;
        await Dialogs.ExportChoice(c => choice = c).ShowDialog<bool>(x.Owner);
        if (choice is not { } c)
        {
            return;
        }

        var file = await x.Owner.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = T.Get("transfer.export.title"),
            SuggestedFileName = DataExport.FileName,
            DefaultExtension = "json",
            FileTypeChoices = [new FilePickerFileType("JSON") { Patterns = ["*.json"] }],
        });
        if (file?.TryGetLocalPath() is not { } path)
        {
            return;
        }

        try
        {
            DataExport.Write(path, DataExport.Build(c.Parts, c.All, DataFiles.Mine, DateOnly.FromDateTime(DateTime.Today)));
            Toast.Show(T.Get("viewer.export.done", ("path", path)), "export", 4);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Toast.Show(T.Get("viewer.export.failed", ("error", e.Message)), "warning", 8); }
    }

    private static void Import(Ctx x) => Fire.Forget(ImportAsync(x));

    private static async Task ImportAsync(Ctx x)
    {
        var files = await x.Owner.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = T.Get("transfer.import.title"),
            FileTypeFilter = [new FilePickerFileType("JSON") { Patterns = ["*.json"] }]
        });
        if (files.Count == 0 || files[0].TryGetLocalPath() is not { } path)
        {
            return;
        }

        ImportPlan plan;
        try
        {
            plan = DataImport.Plan(await File.ReadAllTextAsync(path), DataFiles.Mine) with { From = Path.GetFileName(path) };
        }
        catch (ImportRefusedException e)
        {
            await Dialogs.Message(x.Owner, T.Get("transfer.cannot"), T.Error(e), warn: true);
            return;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            await Dialogs.Message(x.Owner, T.Get("transfer.cannot"), T.Error(e), warn: true);
            return;
        }

        if (plan.Changes.Count == 0 && plan.MissingProjects.Count == 0)
        {
            await Dialogs.Message(x.Owner, T.Get("transfer.nothing"), string.Join("\n", [T.Get("transfer.nothing.text"), .. plan.Notes.Select(T.Get)]));
            return;
        }

        Dictionary<string, string>? moved = null;
        await Dialogs.ImportPreview(plan, m => moved = m).ShowDialog<bool>(x.Owner);
        if (moved == null)
        {
            return;
        }

        try
        {
            var backup = DataImport.Apply(plan, DataFiles.Mine, moved, DateTime.Now);
            Toast.Show(backup == null ? T.Get("transfer.nothingChanged") : T.Get("transfer.done", ("path", backup)), "info", 6);
            x.Reload();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException) { Toast.Show(T.Get("transfer.stopped", ("error", T.Error(e))), "warning", 8); }
    }
}
