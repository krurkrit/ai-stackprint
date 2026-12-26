// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// After a crash, a card at the bottom right: report it on GitHub (opens a prefilled new-issue page; the user reviews and submits it there),
/// open crash.log, or close. Nothing is sent by the app. The link is built by <see cref="CrashReport"/> in Core.
/// </summary>
internal static class CrashNotice
{
    private static Border? _card;

    public static void Show(Ctx x)
    {
        Toast.Unpin(_card);
        _card = new Border
        {
            CornerRadius = new CornerRadius(Radius.L),
            BorderThickness = new Thickness(Stroke.Thin),
            Padding = new Thickness(Space.XL, Space.L),
            MaxWidth = Widths.Text,
            HorizontalAlignment = HorizontalAlignment.Right,
            Child = new StackPanel
            {
                Spacing = Space.M,
                Children =
                {
                    Row(Icon("warning", IconSize.S).Themed(Avalonia.Controls.Documents.TextElement.ForegroundProperty, WarningMark), Txt(T.Get("crash.title"), TextSize.Badge, true)),
                    Txt(T.Get("crash.about"), TextSize.Description, false, Muted),
                    GoBack(x),
                    Row(Btn(T.Get("crash.report"), () =>
                    {
                        Report(x);
                        Toast.Unpin(_card);
                    }, true, "open"),
                        Btn(T.Get("crash.open"), () => PathUtil.OpenFile(CrashLog.File)),
                        Btn(T.Get("common.close"), () => Toast.Unpin(_card)))
                }
            }
        }.Themed(Border.BackgroundProperty, Surface).Themed(Border.BorderBrushProperty, BorderKey);
        Toast.Pin(_card);
    }

    /// <summary>"Go back to 0.8.0" when the crash came within two minutes of the first start after an update of an installed copy; the confirm of Settings › Updates follows.</summary>
    private static Control GoBack(Ctx x) =>
        x.S.State.JustUpdatedFrom is { } from && Version.TryParse(from, out var v) && SelfUpdate.CanInstall
            ? Btn(T.Get("crash.goBack", ("version", from)), () =>
            {
                Toast.Unpin(_card);
                Fire.Forget(UpdateView.GoBackAsync(x, v));
            }, false, "arrow_reset")
            : new Border();

    private static void Report(Ctx x) => Fire.Forget(ReportAsync(x));

    private static async Task ReportAsync(Ctx x)
    {
        if (CrashReport.ForLastCrash() is not { } url)
        {
            Toast.Show(T.Get("crash.empty"), "warning", 6);
            return;
        }

        if (!await x.Owner.Launcher.LaunchUriAsync(new Uri(url)))
        {
            Toast.Show(T.Get("crash.noBrowser", ("path", CrashLog.File)), "warning", 8);
        }
    }
}
