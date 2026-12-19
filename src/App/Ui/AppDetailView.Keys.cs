// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>An app's Keys and sign-in card: the same rows as the Permissions tab (<see cref="KeysTable"/>), for this app only.</summary>
internal partial class AppDetailView
{
    private Control? Keys(AppDefinition d)
    {
        var rows = x.Keys().Rows(d);
        if (rows.Count == 0)
        {
            return null;
        }

        var all = Btn("Every app", x.ShowKeys, false, "key").With(b => ToolTip.SetTip(b, "Keys and sign-in of every app, on the Permissions page"));
        return Section("key", "Keys and sign-in", Table.Build(KeysTable.Columns(false), [.. rows.Select(r => KeysTable.Row(x, r, false))], ""), all);
    }
}
