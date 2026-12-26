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
            return Row(IconBtn("delete", "Remove this account", () => RemoveAccount(x, d)), refresh);
        }

        return LimitProviders.Find(d.Limits)?.FolderVariable == null
            ? refresh
            : Row(Btn("Add account", () => AddAccount(x, d), false, "add").With(b => b.MinHeight = Sizes.CompactControl), refresh);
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
        if (!await Dialogs.Confirm(x.Owner, $"Another {d.Name} account",
            $"Sign the other account into a folder of its own first, so it does not replace this one. In a terminal:\n\n{set}\n\nThen choose that folder.", "Choose folder"))
        {
            return;
        }

        var picked = await x.Owner.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = $"The other account's {d.Name} folder" });
        if (picked.Count == 0 || picked[0].TryGetLocalPath() is not { } folder)
        {
            return;
        }

        if (!HasSignIn(p, folder) && !LimitAccounts.Looks(d, folder))
        {
            await Dialogs.Message(x.Owner, "No sign-in there", $"{folder} holds no {d.Name} sign-in, settings or sessions. Run the sign-in command above with this folder, then add it again.", warn: true);
            return;
        }

        if (LimitAccounts.Add(x.S.Settings, d, folder, p.OwnFolder(PathUtil.Home)) is not { } account)
        {
            await Dialogs.Message(x.Owner, "Already shown", "That folder's account is already shown.");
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
        if (!await Dialogs.Confirm(x.Owner, $"Remove {d.Name}", $"Stops showing this account, and deletes the alert rules made for it alone. {d.AccountFolder} and its sign-in stay as they are.", "Remove", danger: true))
        {
            return;
        }

        LimitAccounts.Remove(x.S.Settings, d.Id);
        SettingsStore.Save(x.S.Settings);
        x.Limits.Forget(d.Id);
        x.Rescan();
    }
}
