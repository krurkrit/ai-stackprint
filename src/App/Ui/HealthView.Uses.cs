// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>The Health rows that come from the session logs (<see cref="UseFindings"/>): the logs are read when the page shows, the other rows do not wait for them.</summary>
internal partial class HealthView
{
    private List<HealthIssue> _fromUses = [];
    private Dictionary<Hook, HookUse> _hooks = [];
    private Action? _show;

    private void LeaveUses()
    {
        x.Uses.Forget(_show);
        _show = null;
    }

    /// <summary>A line on the page says so while the logs are read the first time; later the last read shows at once.</summary>
    private void ReadUses(List<Control> page)
    {
        if (!x.ShownDefs.Exists(ItemUseReader.Supports))
        {
            _fromUses = [];
            return;
        }

        var host = new ContentControl();
        var first = x.Uses.ByApp == null;
        if (first)
        {
            page.Add(host);
        }

        _show = () =>
        {
            Find(x.Uses.ByApp!);
            if (first)
            {
                Avalonia.Threading.Dispatcher.UIThread.Post(() => host.IsVisible = false);   // after Busy has put its result there
            }

            Fill();
        };
        x.Uses.Read(host, _show);
    }

    private void Find(Dictionary<string, ItemUses> logs)
    {
        _hooks = UseMatch.Hooks(x.S.Hooks, logs).Hooks;
        var skills = UseMatch.Items([.. x.S.Items.Where(i => i.Kind == "Skill")], logs);
        _fromUses = [.. UseFindings.Hooks(_hooks, UseCells.Today), .. UseFindings.Skills(skills, UseCells.Today, ItemBrowser.Installed), .. FindUnused(logs)];
    }

    private static StackPanel HookName(Hook h) => new()
    {
        Children =
        {
            Txt(h.EventLabel, TextSize.Body, true),
            (h.Type == "command" ? Mono(h.What) : Txt(h.What, TextSize.Description)).With(t =>
            {
                t.MaxLines = 2;
                t.TextTrimming = Avalonia.Media.TextTrimming.CharacterEllipsis;
                ToolTip.SetTip(t, h.What);
            })
        }
    };

    /// <summary>The button of a row from the logs; null for another row.</summary>
    private Control? UseButton(HealthIssue i) => i.Fix switch
    {
        UseFindings.LastError => FailedButtons(i.Hook!),
        UseFindings.ShowTime => Right(Btn(T.Get("health.hooks.showTime"), () => UseTabs.OpenHooks(x, true))),
        UseFindings.Review => Right(Btn(T.Get("health.skills.review"), () => AppActions.RemoveUnused(x, [.. i.Items]))),
        UseFindings.ReviewServers or UseFindings.ReviewPlugins => ReviewButton(i),
        _ => null
    };

    private StackPanel FailedButtons(Hook h)
    {
        var row = new StackPanel { Orientation = Avalonia.Layout.Orientation.Horizontal, Spacing = Space.M, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right };
        if (_hooks.GetValueOrDefault(h)?.LastFailure is { } last)
        {
            row.Children.Add(Btn(T.Get("uses.lastError"), () => _ = Dialogs.HookError(x, h, last)));
        }

        if (HookFix(h) is { } fix)
        {
            row.Children.Add(fix);
        }

        return row;
    }

    /// <summary>The finding, and for a plugin's hook which plugin it is from.</summary>
    private static Control FindingText(HealthIssue i)
    {
        var text = Txt(T.Get(i.Finding.Text), TextSize.Description);
        return i.Hook?.Plugin is { } plugin
            ? new StackPanel { Spacing = Space.XXS, Children = { text, Txt(T.Get("health.hooks.fromPlugin", ("plugin", plugin)), TextSize.Description, false, Muted) } }
            : text;
    }

    private static Button Right(Button b) => b.With(c => c.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right);
}
