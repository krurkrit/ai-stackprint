// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

using Avalonia.Controls;

namespace AiStackprint.Ui;

/// <summary>The app page's Account drop-down, with more than one account: everything found, or only what one account's folder holds.</summary>
internal partial class AppDetailView
{
    private string? _account;   // the app id of the account shown ("claude-code@work", or the app's own id); null: all
    private string? _accountApp;   // the app it belongs to: reset when another app opens

    /// <summary>The page's app and its accounts; a route to an account (<c>App:claude-code@work</c>) opens the app's page showing that account.</summary>
    private (AppDefinition App, List<AppDefinition> Accounts) Pick(AppDefinition d)
    {
        var app = d.AccountOf is { } of && x.S.Def(of) is { } own ? own : d;
        if (d.AccountOf != null)
        {
            _account = d.Id;
        }
        else if (_accountApp != d.Id || (_account != null && _account != d.Id))
        {
            _account = null;
        }

        _accountApp = app.Id;
        return (app, [.. x.S.Accounts.Where(a => a.AccountOf == app.Id)]);
    }

    private bool Shows(Item i, List<AppDefinition> accounts) => _account == null ? i.App == _accountApp || accounts.Exists(a => a.Id == i.App) : i.App == _account;

    private ComboBox AccountPick(AppDefinition app, List<AppDefinition> accounts)
    {
        string?[] ids = [null, app.Id, .. accounts.Select(a => a.Id)];
        return AlertHoursPick.Pick([T.Get("accounts.all"), T.Get("accounts.default"), .. accounts.Select(a => a.AccountName!)], Math.Max(0, Array.IndexOf(ids, _account)), i =>
        {
            if (ids[i] == _account)
            {
                return;
            }

            _account = ids[i] == app.Id ? app.Id : null;
            x.Go("App:" + (ids[i] ?? app.Id));
        }).With(c => Avalonia.Automation.AutomationProperties.SetName(c, T.Get("accounts.account")));
    }
}
