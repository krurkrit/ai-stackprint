// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>The Provider filter of the Usage page (<see cref="ProviderUse"/>): every card below it shows only the chosen providers' models.</summary>
internal partial class UsageView
{
    private readonly HashSet<string> _offProviders = [];
    private FilterMenu? _providers;

    /// <summary>What the page read: the use, the limit readings, and which provider each model belongs to with what each cost.</summary>
    private sealed record Use(List<AppUsage> Apps, Dictionary<string, ReadingDays> Readings, ProviderUse Providers, List<(string Id, decimal? Cost)> Costs);

    private FilterMenu ProviderMenu()
    {
        _providers?.Release();
        var costs = () => _last?.Costs ?? [];
        return _providers = new FilterMenu(T.Get("filter.provider"), () => [.. costs().Select(c => (T.Get(ProviderUse.Name(c.Id)), c.Id, -1))], _offProviders, () =>
        {
            if (_last is { } use)
            {
                _host.Content = Filtered(use);   // only the cards: the menu stays open
            }
        }, id => costs().Find(c => c.Id == id).Cost is { } c ? UsageCard.Money(c) : "–", selectAll: true);
    }

    /// <summary>The cards for the providers left on. A provider with no use in this period is not offered, so it cannot leave the page empty.</summary>
    private Control Filtered(Use use)
    {
        var offered = use.Costs.Select(c => c.Id).ToList();
        if (offered.TrueForAll(_offProviders.Contains))
        {
            _offProviders.ExceptWith(offered);
        }

        var off = offered.Where(_offProviders.Contains).ToHashSet();
        _providers?.Update(off.Count);
        if (off.Count == 0)
        {
            return Show(use.Apps, use.Readings);
        }

        var names = string.Join(", ", offered.Where(id => !off.Contains(id)).Select(id => T.Get(ProviderUse.Name(id))));
        var note = Txt(T.Get("usage.onlyProviders", ("providers", names)), TextSize.Description, false, Muted).With(t => t.TextWrapping = Avalonia.Media.TextWrapping.Wrap);
        return new StackPanel { Spacing = Space.L, Children = { note, Show(use.Providers.Without(use.Apps, off), []) } };   // limit readings name no model, so their cards are left out
    }
}
