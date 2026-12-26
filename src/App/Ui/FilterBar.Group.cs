// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Avalonia.Controls;
using Avalonia.Layout;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>The Group by choice of a <see cref="FilterBar{TItem}"/>.</summary>
internal sealed partial class FilterBar<TItem>
{
    /// <summary>
    /// Toggles in one group when two or more groupings are offered (Apps: Category and Status); a check box for a single one (Skills: Invoked by),
    /// since one toggle alone looked like a plain button.
    /// </summary>
    private Control GroupChoice(ISet<string> on)
    {
        void Flip(string v)
        {
            if (!on.Remove(v))
            {
                on.Add(v);
            }

            _changed();
        }

        if (_groupOffered.Count == 1)
        {
            var (label, value) = _groupOffered[0];
            return Check(T.Get(label), on.Contains(value), _ => Flip(value)).With(c => c.VerticalAlignment = VerticalAlignment.Center);
        }

        return Toggles([.. _groupOffered.Select(o => (T.Get(o.Label), o.Value))], on, Flip);
    }
}
