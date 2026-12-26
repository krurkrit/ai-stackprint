// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>The Provider column and filter on Apps (<see cref="AppProviders"/>): read in the background once per scan, so the column fills in after the page shows.</summary>
internal partial class AppsView
{
    private const string NotKnown = "Not known";   // a value of the Provider filter; shown with ProviderName

    private readonly HashSet<string> _offProviders = [];
    private Dictionary<string, AppProviders>? _providers;   // the last read, kept on screen while the next one runs
    private object? _providersOf;   // the scan it was read (or is being read) for

    private void ReadProviders()
    {
        if (!ReferenceEquals(_providersOf, x.S.Items))
        {
            _providersOf = x.S.Items;
            Fire.Forget(ReadProvidersAsync());
        }
    }

    private async Task ReadProvidersAsync()
    {
        var (defs, items, projects) = (x.ShownDefs, x.S.Items, x.S.Projects.ToList());
        var read = await Task.Run(() => AppProviders.Of(defs, UsageReport.Compute(defs, projects, DateTime.Today.AddDays(1 - ProviderCards.Days), default, x.Archive), items, x.Routes(),
            ModelCatalog.Load(), PathUtil.Home));
        if (!ReferenceEquals(_providersOf, items))
        {
            return;   // a newer scan is being read
        }

        _providers = read;
        if (_open)
        {
            Fill();
        }
    }

    private AppProviders? ProvidersOf(AppInfo a) => _providers?.GetValueOrDefault(a.Id);

    private static string ProviderName(string value) => value == NotKnown ? T.Get("apps.provider.notKnown") : value;

    private IEnumerable<string> ProviderNames(AppInfo a) => ProvidersOf(a) is { Ids.Count: > 0 } p ? p.Ids.Select(ModelNames.Provider) : [NotKnown];

    /// <summary>The app's providers and under them how that is known; quiet while not known.</summary>
    private Control ProviderCell(AppInfo a)
    {
        if (!a.Installed || _providers == null)
        {
            return Txt(a.Installed ? T.Get("apps.reading") : "–", TextSize.Description, false, Muted);
        }

        var names = string.Join(", ", ProviderNames(a).Select(ProviderName));
        var known = ProvidersOf(a) is { Ids.Count: > 0 };
        return new StackPanel
        {
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
            Children = { Txt(names, TextSize.TableCell, false, known ? Text : Muted), Txt(T.Said(ProvidersOf(a)?.From), TextSize.Description, false, Muted) }
        };
    }
}
