// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Platform.Storage;

namespace AiStackprint.Ui;

/// <summary>Save a copy…, Add from file…, Export… and Remove.</summary>
internal static partial class LanguageSection
{
    private static async Task CopyAsync(Ctx x)
    {
        if (await Dialogs.Text(x.Owner, T.Get("language.copy.title", ("name", "English")), T.Get("language.copy.text", ("name", "English")), T.Get("language.copy.name"), T.Get("language.copy.go")) is not { } name)
        {
            return;
        }

        try
        {
            x.Go($"{Page}:{OwnLanguages.Mine.Copy(EnglishTexts.File, name).Id}");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { await Dialogs.Message(x.Owner, T.Get("language.copy.failed"), T.Error(e), warn: true); }
    }

    private static async Task AddAsync(Ctx x)
    {
        var files = await x.Owner.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = T.Get("language.add.title"),
            FileTypeFilter = [new FilePickerFileType("JSON") { Patterns = ["*.json"] }]
        });
        if (files.Count > 0 && files[0].TryGetLocalPath() is { } path)
        {
            await AddFileAsync(x, path);
        }
    }

    /// <summary>Reads the file, shows what it has, and adds it when confirmed.</summary>
    internal static async Task AddFileAsync(Ctx x, string path)
    {
        try
        {
            var (file, why) = OwnLanguages.ReadFile(path);
            if (file == null)
            {
                await Dialogs.Message(x.Owner, T.Get("language.add.failed"), T.Said(why), warn: true);
                return;
            }

            if (await Dialogs.LanguageReview(file, Services.LanguageReview.Of(file)).ShowDialog<bool>(x.Owner))
            {
                OwnLanguages.Mine.Add(file);
                x.Refresh();
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { await Dialogs.Message(x.Owner, T.Get("language.add.failed"), T.Error(e), warn: true); }
    }

    private static async Task ExportAsync(Ctx x, OwnLanguage own)
    {
        var file = await x.Owner.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = T.Get("language.export.title", ("name", own.Name)),
            SuggestedFileName = own.Id + ".json",
            DefaultExtension = "json",
            FileTypeChoices = [new FilePickerFileType("JSON") { Patterns = ["*.json"] }],
        });
        if (file?.TryGetLocalPath() is not { } path)
        {
            return;
        }

        try
        {
            OwnLanguages.Export(own, path);
            Toast.Show(T.Get("viewer.export.done", ("path", path)), "export", 4);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Toast.Show(T.Get("viewer.export.failed", ("error", T.Error(e))), "warning", 8); }
    }

    /// <summary>Asks, then moves the language to the backups folder; the one on screen gives way to System.</summary>
    internal static async Task RemoveAsync(Ctx x, string id, string name, Action before)
    {
        if (!await Dialogs.Confirm(x.Owner, T.Get("language.remove.title", ("name", name)), T.Get("language.remove.text"), T.Get("language.remove"), danger: true))
        {
            return;
        }

        try
        {
            before();
            var to = OwnLanguages.Mine.Remove(id, DateTime.Now);
            var used = x.S.Settings.Language == Value(id);
            if (used)
            {
                Use(x, OwnLanguages.System);
            }

            x.Go(Page);
            if (!used)
            {
                x.Refresh();
            }

            Toast.Show(T.Get("language.removed", ("name", name), ("path", to)), "info", 6);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Toast.Show(T.Get("language.remove.failed", ("error", T.Error(e))), "warning", 8);
            x.Refresh();   // the editor let go of its page
        }
    }
}
