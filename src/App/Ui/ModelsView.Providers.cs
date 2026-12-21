// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>Models › Providers: a card per provider (most tokens first) and the names no provider was found for. The logs are read when the tab opens.</summary>
internal partial class ModelsView
{
    private void FillProvidersPane()
    {
        var host = new ContentControl();
        var defs = x.S.Defs.Where(d => x.ShownApps.Any(a => a.Id == d.Id)).ToList();
        var ctx = x;
        Busy.Into(host, "Reading your logs…", ct => ProviderCards.Read(ctx, defs, ct), ShowProviders);
        _providersPane.Content = new StackPanel
        {
            Spacing = Space.L,
            Children =
            {
                Txt("Which apps use which provider, from the model names in config files and logs and each app's settings. Nothing is sent.", TextSize.Description, false, Muted),
                host
            }
        };
    }

    private static Control ShowProviders(ProviderMap map)
    {
        if (map.Groups.Count == 0 && map.NotMatched.Count == 0)
        {
            return Hint("No model names found yet in your apps' config files or the last 30 days of logs.", null);
        }

        var sp = new StackPanel { Spacing = Space.L };
        sp.Children.AddRange(map.Groups.Select(ProviderCards.Card));
        if (map.NotMatched.Count > 0)
        {
            sp.Children.Add(ProviderCards.NotMatched(map.NotMatched));
        }
        return sp;
    }
}
