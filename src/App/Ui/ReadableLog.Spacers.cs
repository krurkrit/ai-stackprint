// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia;

using Avalonia.Controls;

namespace AiStackprint.Ui;

/// <summary>
/// The steps that are not built still take their room (measured once built, else estimated), so the scrollbar shows where you are among all the steps and does
/// not jump as steps are built and dropped. Dragging it into that room builds the steps there.
/// </summary>
internal partial class ReadableLog
{
    private readonly Border _above = new(), _below = new();
    private readonly Dictionary<LogEntry, double> _heights = [];   // of steps that were built and dropped

    private void Remember(LogEntry e, Control slot)
    {
        if (slot.IsVisible && slot.Bounds.Height > 0)
        {
            _heights[e] = slot.Bounds.Height;
        }
    }

    private double HeightOf(int i)
    {
        if (_lines && _hidden.Contains(Steps[i].Role))
        {
            return 0;
        }

        return (_heights.TryGetValue(Steps[i], out var h) ? h : _compact || _lines ? Heights.LogRow : Heights.LogCardEstimate) + _list.Spacing;
    }

    private void SizeSpacers()
    {
        double Room(int from, int to)
        {
            var sum = 0d;
            for (var i = from; i < to; i++)
            {
                sum += HeightOf(i);
            }

            return Math.Max(0, sum - _list.Spacing);
        }

        _above.Height = Room(0, _lo);
        _below.Height = Room(_hi, Steps.Count);
    }

    /// <summary>Where the built steps start and end in the list; null before they are laid out.</summary>
    private (double Top, double Bottom)? BuiltRange()
    {
        if (_hi <= _lo || !_slots.TryGetValue(Steps[_lo], out var first) || !_slots.TryGetValue(Steps[_hi - 1], out var last)
            || first.TranslatePoint(default, _list) is not { } top || last.TranslatePoint(default, _list) is not { } end)
        {
            return null;
        }

        return (top.Y, end.Y + last.Bounds.Height);
    }

    /// <summary>The view holds none of the built steps (the scrollbar was dragged far): builds the ones at this place instead.</summary>
    private bool JumpedPastBuilt()
    {
        var y = _scroll.Offset.Y;
        if (BuiltRange() is not { } built || !((_lo > 0 && y + _scroll.Viewport.Height <= built.Top) || (_hi < Steps.Count && y >= built.Bottom)))
        {
            return false;
        }

        var at = 0;
        if (y < built.Top)
        {
            for (var top = built.Top - _above.Height; at < _lo - 1 && top + HeightOf(at) <= y; at++)
            {
                top += HeightOf(at);
            }
        }
        else
        {
            at = _hi;
            for (var top = built.Bottom; at < Steps.Count - 1 && top + HeightOf(at) <= y; at++)
            {
                top += HeightOf(at);
            }
        }

        BuildAround(at);
        return true;
    }
}
