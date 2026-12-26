// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Ui;

/// <summary>Tray and widget in another language.</summary>
internal sealed partial class AppHost
{
    /// <summary>The tray menu and the widget in the language chosen now. While its texts are typed, the widget changes only its rows; <see cref="RemakeWidget"/> follows.</summary>
    public void Relanguage(bool typing)
    {
        _settings?.Close();
        _tray?.Relanguage();
        if (typing)
        {
            _widget?.Update();
        }
        else
        {
            RemakeWidget();
        }
    }

    /// <summary>The widget made again: its title and buttons keep the texts they were made with.</summary>
    public void RemakeWidget()
    {
        if (_widget is { } old && !Quitting)
        {
            old.Close();
            _widget = null;
            SyncWidget();
        }
    }
}
