// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Media;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// An app's accounts (<see cref="LimitAccounts"/>) on its page: each one's folder, its live limits and whether its session logs are read; and the
/// Dashboard's offer of a folder that looks like another account.
/// </summary>
internal static class AccountsCard
{
    /// <summary>The app's own sign-in and the accounts added; null while there is only its own.</summary>
    public static Control? Build(Ctx x, AppDefinition d, IReadOnlyList<AppDefinition> accounts)
    {
        if (accounts.Count == 0)
        {
            return null;
        }

        var rows = accounts.Prepend(d).Select(a => new TableRow(
        [
            Txt(a.AccountName ?? T.Get("accounts.default"), TextSize.Body, true), Mono(a.AccountFolder ?? PathUtil.Expand(d.Home?.Path ?? "")), Limits(x, a),
            a.AccountOf == null ? Txt(T.Get("accounts.usage.always"), TextSize.TableCell, false, Muted) : Usage(x, a),
            a.AccountOf == null ? new Panel() : Row(IconBtn("edit", T.Get("accounts.rename"), () => Fire.Forget(RenameAsync(x, a))), IconBtn("delete", T.Get("accounts.remove"), () => LimitsView.RemoveAccount(x, a)))
        ]));
        var note = Txt(T.Get("accounts.note"), TextSize.Description, false, Muted)
            .With(t => t.TextWrapping = TextWrapping.Wrap);
        return Section("people", T.Get("accounts.title"), new StackPanel
        {
            Spacing = Space.L,
            Children = { Table.Build([Cols.Name(T.Get("accounts.account"), "1*"), new Col(T.Get("accounts.folder"), "2*"), Cols.Fixed(T.Get("accounts.limits"), Widths.ColStatus), Cols.Fixed(T.Get("usage.title"), Widths.ColStatus), Cols.Actions()], rows), note }
        });
    }

    private static ToggleSwitch Limits(Ctx x, AppDefinition a)
    {
        var on = x.S.Settings.LimitsEnabled;
        var sw = Switch(on.Contains(a.Id), T.Get("accounts.limitsOf", ("account", a.Name)));
        sw.IsCheckedChanged += (_, _) =>
        {
            if (sw.IsChecked == true && !on.Contains(a.Id))
            {
                sw.IsChecked = false;   // on only once the dialog is accepted, which draws the page again
                LimitsView.Consent(x, a);
            }
            else if (sw.IsChecked != true && on.Remove(a.Id))
            {
                SettingsStore.Save(x.S.Settings);
            }
        };
        return sw;
    }

    private static ToggleSwitch Usage(Ctx x, AppDefinition a)
    {
        var sw = Switch(x.S.Settings.LimitAccounts.Find(l => LimitAccounts.Id(l) == a.Id)?.Usage == true, T.Get("accounts.usageOf", ("account", a.Name)));
        sw.IsCheckedChanged += (_, _) => Change(x, a, l => l with { Usage = sw.IsChecked == true });
        return sw;
    }

    private static ToggleSwitch Switch(bool on, string name) =>
        new ToggleSwitch { IsChecked = on, OnContent = null, OffContent = null, MinWidth = 0 }.With(s => AutomationProperties.SetName(s, name));

    private static async Task RenameAsync(Ctx x, AppDefinition a)
    {
        if (await Dialogs.Text(x.Owner, T.Get("accounts.rename.title"), T.Get("accounts.rename.text", ("folder", a.AccountFolder ?? "")), a.AccountName ?? "", T.Get("accounts.rename")) is { Length: > 0 } name)
        {
            Change(x, a, l => l with { Label = name == l.Name ? null : name });
        }
    }

    private static void Change(Ctx x, AppDefinition a, Func<LimitAccount, LimitAccount> change)
    {
        LimitAccounts.Change(x.S.Settings, a.Id, change);
        SettingsStore.Save(x.S.Settings);
        x.Rescan();   // the scan's rows carry the account's name, and Usage and Logs read again
    }

    /// <summary>The first folder found that looks like another account: Add account, or Not now (that folder is not offered again); null when there is none.</summary>
    public static Control? Offer(Ctx x)
    {
        if (x.S.FoundAccounts is not [var (app, folder), ..])
        {
            return null;
        }

        var text = new StackPanel
        {
            Spacing = Space.XXS,
            Children = { Txt(T.Get("accounts.found", ("app", app.Name)), TextSize.Body, true), Txt(T.Get("accounts.found.text", ("folder", folder)), TextSize.Description, false, Muted).With(t => t.TextWrapping = TextWrapping.Wrap) }
        };
        var buttons = Row(Btn(T.Get("accounts.found.notNow"), () => Decline(x, folder)), Btn(T.Get("accounts.add"), () => Fire.Forget(LimitsView.AddFoundAsync(x, app, folder)), true, "add"));
        var row = new DockPanel();
        buttons.VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center;
        DockPanel.SetDock(buttons, Dock.Right);
        row.Children.Add(buttons);
        row.Children.Add(text);
        return Card(row);
    }

    private static void Decline(Ctx x, string folder)
    {
        x.S.State.AccountsDeclined.Add(folder);
        x.S.FoundAccounts.RemoveAll(f => f.Folder == folder);
        StateStore.Save(x.S.State);
        x.Refresh();
    }
}
