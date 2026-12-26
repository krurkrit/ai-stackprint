// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia.Controls;
using Avalonia.Platform.Storage;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>Add account and Remove on a limits card (<see cref="LimitAccounts"/>).</summary>
internal static partial class LimitsView
{
    private static string AccountName(AppDefinition d) => d.AccountName ?? "";

    private static Control AccountButtons(Ctx x, AppDefinition d, Control refresh)
    {
        if (d.AccountOf != null)
        {
            return Row(IconBtn("delete", T.Get("limits.account.remove"), () => RemoveAccount(x, d)), refresh);
        }

        return LimitProviders.Find(d.Limits)?.FolderVariable == null
            ? refresh
            : Row(Btn(T.Get("limits.account.add"), () => AddAccount(x, d), false, "add").With(b => b.MinHeight = Sizes.CompactControl), refresh);
    }

    public static bool CanAddAccount(AppDefinition d) => d.AccountOf == null && LimitProviders.Find(d.Limits)?.FolderVariable != null;

    public static void AddAccount(Ctx x, AppDefinition d) => Fire.Forget(AddAccountAsync(x, d));

    public static void RemoveAccount(Ctx x, AppDefinition d) => Fire.Forget(RemoveAccountAsync(x, d));

    private static async Task AddAccountAsync(Ctx x, AppDefinition d)
    {
        var p = LimitProviders.Find(d.Limits)!;
        var command = string.Join(' ', p.SignIn!);
        var example = Path.Combine(PathUtil.Home, $".{d.Id}-work");
        var set = OperatingSystem.IsWindows() ? $"$env:{p.FolderVariable} = \"{example}\"; {command}" : $"{p.FolderVariable}=\"{example}\" {command}";
        if (!await Dialogs.Confirm(x.Owner, T.Get("limits.account.another", ("app", d.Name)),
            T.Get("limits.account.how", ("command", set)), T.Get("limits.account.choose")))
        {
            return;
        }

        var picked = await x.Owner.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = T.Get("limits.account.folder", ("app", d.Name)) });
        if (picked.Count == 0 || picked[0].TryGetLocalPath() is not { } folder)
        {
            return;
        }

        if (!HasSignIn(p, folder) && !LimitAccounts.Looks(d, folder))
        {
            await Dialogs.Message(x.Owner, T.Get("limits.account.noSignIn"), T.Get("limits.account.noSignIn.text", ("folder", folder), ("app", d.Name)), warn: true);
            return;
        }

        if (LimitAccounts.Add(x.S.Settings, d, folder, p.OwnFolder(PathUtil.Home)) is not { } account)
        {
            await Dialogs.Message(x.Owner, T.Get("limits.account.shown"), T.Get("limits.account.shown.text"));
            return;
        }

        await AddedAsync(x, p, account);
    }

    /// <summary>Adds a folder found beside the app's own (the Dashboard's offer).</summary>
    public static async Task AddFoundAsync(Ctx x, AppDefinition d, string folder)
    {
        var p = LimitProviders.Find(d.Limits)!;
        if (LimitAccounts.Add(x.S.Settings, d, folder, p.OwnFolder(PathUtil.Home)) is { } account)
        {
            await AddedAsync(x, p, account);
        }
    }

    /// <summary>Saved, scanned, and its live limits offered when it is signed in.</summary>
    private static async Task AddedAsync(Ctx x, ILimitProvider p, LimitAccount account)
    {
        SettingsStore.Save(x.S.Settings);
        x.S.FoundAccounts.RemoveAll(f => f.Folder == account.Folder);
        x.Rescan();
        if (HasSignIn(p, account.Folder))
        {
            await ConsentAsync(x, x.S.Def(LimitAccounts.Id(account))!);
        }
    }

    private static bool HasSignIn(ILimitProvider p, string folder)
    {
        try
        {
            return p.CredentialIn(folder) != null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            return false;
        }
    }

    private static async Task RemoveAccountAsync(Ctx x, AppDefinition d)
    {
        if (!await Dialogs.Confirm(x.Owner, T.Get("limits.account.removeTitle", ("app", d.Name)), T.Get("limits.account.remove.text", ("folder", d.AccountFolder ?? "")), T.Get("limits.account.remove.button"), danger: true))
        {
            return;
        }

        LimitAccounts.Remove(x.S.Settings, d.Id);
        SettingsStore.Save(x.S.Settings);
        x.Limits.Forget(d.Id);
        x.Rescan();
    }
}
