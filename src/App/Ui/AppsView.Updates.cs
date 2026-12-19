// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>The Apps page's Update column and Updates filter: what the daily check (<see cref="UpdateChecker"/>) found for each app.</summary>
internal partial class AppsView
{
    private const string NotChecked = "Not checked";
    private readonly HashSet<string> _offUpdates = [];

    /// <summary>The column is there while the check is on and has seen an app.</summary>
    private bool ShowUpdates => x.S.Settings.CheckItemUpdates && x.S.Updates.Items.Any(i => i.Kind == "App");

    private UpdateItem? UpdateOf(Models.AppInfo a) => x.S.Updates.Items.FirstOrDefault(i => i.Kind == "App" && i.App == a.Id);

    private static readonly Func<IEnumerable<string>, IEnumerable<string>> _updateOrder = vs => UpdateStatus.All.Append(NotChecked).Where(vs.Contains);

    /// <summary>Shows only the apps with a newer version (the Dashboard's Updates card); the search, the other filters and the grouping go back to their start.</summary>
    public void OnlyUpdates()
    {
        _q = "";
        _search.Text = "";
        Bar().Clear();
        Bar().Only("Updates", UpdateStatus.Available);
    }

    /// <summary>The installed version; an update icon after it when a newer one exists (its tip: "old → new"; a click updates, after a confirm that shows the command; a spinner with "Updating to x" while it runs). A version that cannot be read shows a dash with the reason as its tip. Empty for an app no check has seen.</summary>
    private Control UpdateCell(Models.AppInfo a)
    {
        if (UpdateOf(a) is not { } u)
        {
            return new Panel();
        }

        if (string.IsNullOrEmpty(u.Installed))
        {
            return Txt("–", TextSize.Small, false, Muted).With(t => ToolTip.SetTip(t, u.Why ?? u.Status));
        }

        var version = Mono(u.Installed, TextSize.Caption);
        if (!u.Available)
        {
            return version;
        }

        if (x.S.UpdatingApps.TryGetValue(a.Id, out var target))
        {
            var busy = Row(version, Busy.Spinner(IconSize.XS, SuccessKey));
            ToolTip.SetTip(busy, $"Updating to {target}…");
            return busy;
        }

        var def = x.S.Def(a.Id);
        var can = def != null && UpdateManager.Command(def, u) != null;
        var icon = Icon("arrow_sync", IconSize.XS).Themed(Avalonia.Controls.Documents.TextElement.ForegroundProperty, SuccessKey);
        var tip = $"{u.Installed} → {u.Latest}";
        if (!can)
        {
            var plain = Row(version, icon);
            ToolTip.SetTip(plain, tip + " · open the app to update");
            return plain;
        }

        var click = new Button { Content = icon, Padding = new(0), Background = Avalonia.Media.Brushes.Transparent, BorderThickness = new(0), Cursor = new(Avalonia.Input.StandardCursorType.Hand) };
        click.Click += (_, _) => UpdateView.UpdateApp(x, def!, u);
        Avalonia.Automation.AutomationProperties.SetName(click, $"Update {a.Name}");
        ToolTip.SetTip(click, tip + " · click to update");
        return Row(version, click);
    }
}
