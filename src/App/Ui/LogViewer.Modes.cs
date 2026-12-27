// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;

namespace AiStackprint.Ui;

/// <summary>The view switch: Conversation (cards), Compact (one line per step) and Raw (the file as written), in that order; a text log has Lines and Raw.</summary>
internal partial class LogViewer
{
    private bool IsCompact => ShowReadable && Compact && !IsLines;

    private Control ModeSwitch(Action rebuild)
    {
        var group = new StackPanel { Orientation = Avalonia.Layout.Orientation.Horizontal, Spacing = Space.XXS };
        void Add(string text, string icon, string tip, bool on, Action set)
        {
            var b = new ToggleButton
            {
                Content = W.Icon(icon, IconSize.S),
                IsChecked = on,
                Height = Theme.InputHeight,   // as the search box and its buttons in the same row
                Padding = new Thickness(Space.L, Space.XS),
                VerticalContentAlignment = Avalonia.Layout.VerticalAlignment.Center
            };
            ToolTip.SetTip(b, text + ": " + tip);   // an icon alone: the tip names it
            Avalonia.Automation.AutomationProperties.SetName(b, text);
            b.IsCheckedChanged += (_, _) =>
            {
                if (b.IsChecked != true || on)
                {
                    b.IsChecked = on;   // the view in use stays selected
                    return;
                }

                RememberPlace();
                set();
                rebuild();
            };
            group.Children.Add(b);
        }

        if (IsLines)
        {
            Add(T.Get("viewer.mode.lines"), "text_bullet_list", T.Get("viewer.mode.lines.tip"), ShowReadable, () => Readable = true);
        }
        else
        {
            Add(T.Get("viewer.mode.conversation"), "chat_multiple", T.Get("viewer.mode.conversation.tip"), ShowReadable && !Compact, () =>
            {
                Readable = true;
                Compact = false;
            });
            Add(T.Get("viewer.mode.compact"), "text_bullet_list", T.Get("viewer.mode.compact.tip"), IsCompact, () =>
            {
                Readable = true;
                Compact = true;
            });
        }
        Add(T.Get("viewer.mode.raw"), "code", T.Get("viewer.mode.raw.tip"), !ShowReadable, () => Readable = false);

        return group;
    }
}
