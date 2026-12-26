// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// Only the steps near the view are built: scrolling builds the next ones above or below and drops those far away (<see cref="MaxBuilt"/>), so a long part of a log
/// costs no more controls than a short one. Near the first or last quarter of the steps the view asks for the part before or after it (<see cref="Paging"/>).
/// </summary>
internal partial class ReadableLog
{
    private readonly Paging? _paging;
    private bool _asked;                      // the next part has been asked for: once per view
    private Button? _pageUp, _pageDown;       // at the top and bottom of the part: read the part before or after it
    private readonly Dictionary<LogEntry, Control> _slots = [];   // what each built step put in the list (its holder, with a divider above)

    /// <summary>Steps built at most: the ones far from the view are dropped.</summary>
    private int MaxBuilt => More * 5;

    /// <summary>Step <paramref name="i"/> in the list: its holder, with a file divider above it where the file changes.</summary>
    private Control Built(int i)
    {
        var e = Steps[i];
        var holder = Holder(e, i);
        Control? above = null;
        if (_lines && i > 0 && !string.Equals(Steps[i - 1].Source, e.Source, StringComparison.OrdinalIgnoreCase))
        {
            above = Txt(T.Get("steps.fileEnds", ("file", FileName(Steps[i - 1].Source)), ("next", FileName(e.Source))), TextSize.Description, false, Muted).With(t =>
            {
                t.HorizontalAlignment = HorizontalAlignment.Center;
                t.Margin = new Thickness(0, Space.M);
                t.IsHitTestVisible = false;
            });
        }

        Control slot = above == null ? holder : new StackPanel { Children = { above, holder } };
        _slots[e] = slot;
        return slot;
    }

    private string FileName(string? source) => Path.GetFileName(source ?? _paging?.File ?? "");

    /// <summary>Builds up to <paramref name="count"/> more steps after the ones built; the steps far above the view are dropped, and the view stays where it is.</summary>
    private void BuildLater(int count)
    {
        var from = _hi;
        var to = Math.Min(Steps.Count, from + count);
        RemoveEdges();
        for (var i = from; i < to; i++)
        {
            _list.Children.Add(Built(i));
        }

        _hi = to;
        AddEdges();
        if (_hi - _lo > MaxBuilt)
        {
            DropTop(_hi - MaxBuilt);
        }
    }

    /// <summary>Drops the built steps before index <paramref name="to"/>; the view does not move (the offset shrinks by what went).</summary>
    private void DropTop(int to) => KeepingPlace(() =>
    {
        RemoveEdges();
        Unbuild(_lo, to);
        _lo = to;
        AddEdges();
    });

    /// <summary>Takes steps <paramref name="from"/> to <paramref name="to"/> out of the list and forgets their controls.</summary>
    private void Unbuild(int from, int to)
    {
        for (var i = from; i < to; i++)
        {
            var e = Steps[i];
            if (_slots.Remove(e, out var slot))
            {
                Remember(e, slot);
                _list.Children.Remove(slot);
            }

            _holders.Remove(e);
            _controls.Remove(e);
            _showStep.Remove(e);
        }

        if (to >= _hi)
        {
            _hi = Math.Min(_hi, from);
        }
    }

    /// <summary>Builds the steps around step <paramref name="i"/> instead of the ones built and puts it at the top (going to a step far from the view).</summary>
    private void BuildAround(int i)
    {
        var changing = _changing;
        _changing = true;   // or the old offset, far from the new steps, would read as a drag of the scrollbar
        try
        {
            RemoveEdges();
            Unbuild(_lo, _hi);
            _lo = _hi = i;
            BuildLater(More);
            BuildEarlier(More);
            _scroll.UpdateLayout();
            if (_slots.TryGetValue(Steps[i], out var slot) && slot.TranslatePoint(default, _list) is { } place)
            {
                _scroll.Offset = new Vector(_scroll.Offset.X, place.Y);
                _scroll.UpdateLayout();
            }
        }
        finally
        {
            _changing = changing;
        }
    }

    private void RemoveEdges()
    {
        foreach (var b in new Control?[] { _above, _below, _pageUp, _pageDown })
        {
            if (b != null)
            {
                _list.Children.Remove(b);
            }
        }

        _pageUp = _pageDown = null;
    }

    /// <summary>Above and below the steps: the room of those not built, else the button for the part before or after this one.</summary>
    private void AddEdges()
    {
        SizeSpacers();
        if (_lo > 0)
        {
            _list.Children.Insert(_headerCount, _above);
        }
        else if (_paging?.Earlier is { } earlier && Steps.Count > 0)
        {
            _pageUp = PageButton(_paging.EarlierLabel ?? T.Get("steps.showEarlier"), "chevron_up", earlier);
            _list.Children.Insert(_headerCount, _pageUp);
        }

        if (_hi < Steps.Count)
        {
            _list.Children.Add(_below);
        }
        else if (_paging?.Later is { } later && Steps.Count > 0)
        {
            _pageDown = PageButton(_paging.LaterLabel ?? T.Get("steps.showLater"), "chevron_down", later);
            _list.Children.Add(_pageDown);
        }
    }

    private Button PageButton(string text, string icon, Action go) => Btn(text, () => Ask(go), false, icon).With(b =>
    {
        b.HorizontalAlignment = HorizontalAlignment.Center;
        b.Margin = new Thickness(0, Space.M);
    });

    private void Ask(Action go)
    {
        if (_asked)
        {
            return;
        }

        _asked = true;
        foreach (var b in new[] { _pageUp, _pageDown })
        {
            if (b != null)
            {
                b.IsEnabled = false;
                b.Content = Row(Busy.Spinner(), L(T.Get("steps.reading")));
            }
        }

        go();
    }
}
