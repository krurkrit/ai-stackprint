// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>Preferences: appearance, and which apps are shown. Hidden apps are not scanned and do not appear anywhere else.</summary>
internal class SettingsView(Ctx x)
{
    private const string EditorPrefix = "Language:";
    private readonly LanguageEditor _editor = new(x);

    /// <summary>Another page opens: the texts typed in the language editor are saved and its controls dropped.</summary>
    public void Leave() => _editor.Leave();

    /// <summary>The window closes: the texts typed a moment ago are saved.</summary>
    public void Save() => _editor.Save();

    /// <summary>The subpages in the side menu while Settings is open, A to Z: name, icon. About comes last, at the bottom of the menu.</summary>
    public static readonly (string Name, string Icon)[] Pages =
    [
        ("Alerts", "alert_on"),
        ("App visibility", "eye_off"),
        ("Appearance", "text_font"),
        ("Benchmarks", "trophy"),
        ("Export and import", "arrow_swap"),
        ("History", "history"),   // built by HistoryView (MainWindow routes Settings:History to it)
        ("Language", "globe"),
        ("Network", "cloud"),
        ("Projects", "folder"),
        ("Tags", "tag"),
        ("Tray", "tray"),
        ("Updates", "arrow_sync"),
        ("Usage archive", "archive"),
        ("Usage limits", "top_speed")
    ];

    /// <summary>A subpage's name as shown.</summary>
    public static string PageName(string page) => page switch
    {
        "Alerts" => T.Get("settings.page.alerts"),
        "App visibility" => T.Get("settings.page.visibility"),
        "Appearance" => T.Get("settings.page.appearance"),
        "Benchmarks" => T.Get("settings.page.benchmarks"),
        "Export and import" => T.Get("settings.page.transfer"),
        "History" => T.Get("settings.page.history"),
        "Language" => T.Get("settings.page.language"),
        "Network" => T.Get("settings.page.network"),
        "Projects" => T.Get("settings.page.projects"),
        "Tags" => T.Get("settings.page.tags"),
        "Tray" => T.Get("settings.page.tray"),
        "Updates" => T.Get("settings.page.updates"),
        "Usage archive" => T.Get("settings.page.archive"),
        "Usage limits" => T.Get("settings.page.limits"),
        "About" => T.Get("settings.page.about"),
        _ => page
    };

    /// <summary>One subpage (<see cref="Pages"/> or "About").</summary>
    public Control Build(string page) => page switch
    {
        "Alerts" => One(page, AlertsSection.Build(x)),
        "App visibility" => One(page, Visibility()),
        "Benchmarks" => One(page, BenchmarksSection.Build(x)),
        "Export and import" => One(page, TransferSection.Build(x)),
        "Language" => One(page, LanguageSection.Build(x)),
        _ when page.StartsWith(EditorPrefix, StringComparison.Ordinal) => _editor.Build(page[EditorPrefix.Length..]) ?? One("Language", LanguageSection.Build(x)),   // removed or broken meanwhile: the list says so
        "Network" => One(page, NetworkSection.Build(x)),
        "Projects" => One(page, ProjectAppsSection.Build(x)),
        "Tags" => One(page, TagsSection.Build(x)),
        "Tray" => One(page, LimitsView.TraySettingsPage(x)),
        "Usage limits" => One(page, LimitsView.Settings(x)),
        "Usage archive" => One(page, UsageArchiveSection.Build(x)),
        "Updates" => One(page, UpdateView.Settings(x)),
        "About" => One(page, CreditsSection.Build(x)),
        _ => One("Appearance", AppearanceSection.Build(x))
    };

    /// <summary>Every section on one page (tests and screenshots).</summary>
    public Control Build() =>
        Page(Head().With(h => h.Children.Add(H1(T.Get("settings.title")))), AppearanceSection.Build(x), LimitsView.Settings(x), LimitsView.TraySettingsPage(x), AlertsSection.Build(x), UsageArchiveSection.Build(x), UpdateView.Settings(x), LanguageSection.Build(x), NetworkSection.Build(x), BenchmarksSection.Build(x), TransferSection.Build(x),
            ProjectAppsSection.Build(x), TagsSection.Build(x), Visibility(), CreditsSection.Build(x));

    private static Control One(string title, Control section) => Page(Head().With(h => h.Children.Add(H1(PageName(title)))), section);

    private Control Visibility()
    {
        var st = x.S.Settings;
        var notInstalled = new ToggleSwitch
        {
            IsChecked = st.HideNotInstalled,
        };
        notInstalled.IsCheckedChanged += (_, _) => Save(() => st.HideNotInstalled = notInstalled.IsChecked == true);

        var rows = x.S.Defs.OrderBy(d => d.Name, StringComparer.OrdinalIgnoreCase).Select(d =>
        {
            var hidden = st.HiddenApps.Contains(d.Id);
            var info = x.Info(d.Id);
            var shown = new ToggleSwitch
            {
                IsChecked = !hidden,
                OnContent = T.Get("visibility.shown"),
                OffContent = T.Get("visibility.hidden")
            };
            shown.IsCheckedChanged += (_, _) => Save(() =>
            {
                st.HiddenApps.Remove(d.Id);
                if (shown.IsChecked != true)
                {
                    st.HiddenApps.Add(d.Id);
                }
            });
            var status = hidden ? Txt(T.Get("visibility.notScanned"), TextSize.Description, false, Muted) : info?.Installed == true ? Status(T.Get("status.installed")) : Txt(T.Get("status.notFound"), TextSize.Description, false, Muted);
            var origin = d.Origin == AppOrigin.Custom ? T.Get("visibility.custom") : T.Get("visibility.builtIn");
            return new TableRow([AppName(d.Logo, d.Category, d.Name), Txt(AppCategories.One(d.Category), TextSize.TableCell, false, Muted), Txt(origin, TextSize.TableCell, false, Muted), status, shown]);
        });
        var table = Table.Build([Cols.Name(T.Get("column.app")), Cols.Type(T.Get("filter.category")), Cols.Type(T.Get("column.source")), Cols.Status(), Cols.Type(T.Get("visibility.column"))], rows);

        return Section("eye_off", T.Get("settings.page.visibility"), new StackPanel
        {
            Spacing = Space.L,
            Children = {
            Txt(T.Get("visibility.about", ("path", SettingsStore.File)), TextSize.Description, false, Muted),
            TraySettings.Labeled(notInstalled, T.Get("visibility.hideMissing")), table }
        });
    }

    private void Save(Action change)
    {
        change();
        SettingsStore.Save(x.S.Settings);
        x.SettingsChanged = true;   // rescanned when leaving Settings, so the list keeps its scroll position
    }
}
