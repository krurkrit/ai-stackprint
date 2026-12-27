// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Input;
using Avalonia.Layout;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// The tool bar of a page with filters: the search, a filter menu per field (shown when it offers two values or more), Group by toggles and Reset at the end
/// (dimmed while all is as at first), in one row when the window is wide enough; a line under it lists what each filter lets through, the grouping and how many are shown.
/// A list wider than half the page runs in a strip of that width as a <see cref="Marquee"/>.
/// A page registers its fields once (<see cref="Add"/>), builds the bar once per visit (a menu stays open while its check boxes change the list),
/// and on each change passes the items left after the search to <see cref="Apply"/>, which offers the values with counts and returns the items shown.
/// </summary>
internal sealed partial class FilterBar<TItem>
{
    private const double LongShare = 0.5;

    private sealed class Field(string label, HashSet<string> off, Func<TItem, IEnumerable<string>> values, Func<string, string> name, Func<IEnumerable<string>, IEnumerable<string>> order, Func<bool> when)
    {
        public string Label { get; } = label;
        public HashSet<string> Off { get; } = off;
        public Func<TItem, IEnumerable<string>> Values { get; } = values;
        public Func<string, string> Name { get; } = name;
        public Func<IEnumerable<string>, IEnumerable<string>> Order { get; } = order;
        public List<(string Label, string Value, int Count)> Opts { get; set; } = [];
        public FilterMenu? Menu { get; set; }
        public string? Only { get; set; }   // show only this value at the next Apply (a link from another page)
        public bool Now => when();   // off: neither offered nor filtering, its choice kept
        public bool Lets(TItem item) => !Now || Values(item).Any(v => !Off.Contains(v));
    }

    private readonly List<Field> _fields = [];
    private readonly Action _changed, _clearSearch;
    private readonly Func<string> _search;
    private (List<(string Label, string Value)> Opts, HashSet<string> On, string[] Start)? _group;
    private List<(string Label, string Value)> _groupOffered = [];
    private ContentControl? _groupHost;
    private Button? _reset;
    private TextBlock? _summary;
    private WrapPanel? _parts;   // the summary part by part, in place of the one text, while a list runs
    private double _width;
    private int _shown, _total;

    /// <param name="search">The search text now.</param>
    /// <param name="changed">Re-runs the page's list (a filter, the grouping or Reset changed).</param>
    /// <param name="clearSearch">Empties the page's search box and query (Reset).</param>
    public FilterBar(Func<string> search, Action changed, Action clearSearch)
    {
        _search = search;
        _changed = changed;
        _clearSearch = clearSearch;
    }

    /// <summary>A field: its label (a text id, looked up when shown, since a page keeps its fields while the language can change), the unchecked values (kept by the page), each item's values (an item with several shows while any is on), how a value is named and ordered. <paramref name="when"/>: the field counts only while this holds (a tab of the page); its choice is kept for later.</summary>
    public void Add(string label, HashSet<string> off, Func<TItem, IEnumerable<string>> values, Func<string, string>? name = null, Func<IEnumerable<string>, IEnumerable<string>>? order = null, Func<bool>? when = null) =>
        _fields.Add(new Field(label, off, values, name ?? (v => v), order ?? (vs => vs.Order(StringComparer.OrdinalIgnoreCase)), when ?? (() => true)));

    /// <summary>Group by toggles: each on or off on its own; <paramref name="start"/> is the grouping a visit starts with (Reset puts it back).</summary>
    public void GroupBy(IEnumerable<(string Label, string Value)> opts, HashSet<string> on, params string[] start) => _group = ([.. opts], on, start);

    /// <summary>Show only <paramref name="value"/> of the field <paramref name="label"/> (the others unchecked) at the next <see cref="Apply"/>.</summary>
    public void Only(string label, string value)
    {
        if (_fields.FirstOrDefault(f => f.Label == label) is { } f)
        {
            f.Only = value;
        }
    }

    /// <summary>Puts every filter and the grouping back as at first (the search is the page's: it clears its own).</summary>
    public void Clear()
    {
        foreach (var f in _fields)
        {
            f.Off.Clear();
            f.Only = null;
        }

        if (_group is { } g)
        {
            g.On.Clear();
            g.On.UnionWith(g.Start);
        }
    }

    /// <summary>
    /// Offers each field's values among <paramref name="searched"/> (the items the search lets through), each with how many items have it among those the other
    /// filters let through, and returns the items every filter lets through. Unchecked values none of <paramref name="all"/> has any more are dropped (nothing
    /// would undo them); a search does not drop them, so they apply again when it is cleared. <paramref name="groupOffered"/>: the Group by toggles shown now
    /// (null: all of them); a grouping not shown stays on for later.
    /// </summary>
    public List<TItem> Apply(IReadOnlyCollection<TItem> searched, IReadOnlyCollection<TItem> all, IEnumerable<string>? groupOffered = null)
    {
        foreach (var f in _fields)
        {
            if (!f.Now)
            {
                f.Opts = [];
                continue;
            }

            var values = f.Order(searched.SelectMany(f.Values).Distinct()).ToList();
            if (f.Only is { } only && values.Contains(only))
            {
                f.Off.Clear();
                f.Off.UnionWith(values.Where(v => v != only));
            }

            f.Only = null;
            KeepOffered(f.Off, [.. all.SelectMany(f.Values).Distinct()]);
            var others = searched.Where(i => _fields.All(o => o == f || o.Lets(i))).ToList();
            f.Opts = [.. values.Select(v => (f.Name(v), v, others.Count(i => f.Values(i).Contains(v))))];
        }

        var shown = searched.Where(i => _fields.All(f => f.Lets(i))).ToList();
        if (_group is { } g)
        {
            var offered = groupOffered?.ToHashSet();
            _groupOffered = [.. g.Opts.Where(o => offered == null || offered.Contains(o.Value))];
        }

        _shown = shown.Count;
        _total = all.Count;
        Refresh();
        return shown;
    }

    /// <summary>The Group by toggles that are on and shown now (a grouping by a value all items share is left out).</summary>
    public IReadOnlySet<string> Grouping => _group is { } g ? g.On.Where(v => _groupOffered.Any(o => o.Value == v)).ToHashSet() : new HashSet<string>();

    /// <summary>The page was left: drops this visit's controls, so they do not keep the old page in memory (the filters and grouping stay).</summary>
    public void Leave()
    {
        foreach (var f in _fields)
        {
            f.Menu?.Release();
            f.Menu = null;
        }

        _groupHost = null;
        _reset = null;
        _summary = null;
        _parts = null;
    }

    /// <summary>Whether all is as at first: no search, every value of every filter on, the first grouping.</summary>
    public bool AtStart => _search() == "" && _fields.All(f => !f.Now || f.Off.Count == 0) && (_group is not { } g || g.On.SetEquals(g.Start));

    private void Refresh()
    {
        foreach (var f in _fields)
        {
            if (f.Menu is { } m)
            {
                m.IsVisible = f.Opts.Count > 1;
                m.Update(f.Opts.Count);
            }
        }

        if (_groupHost != null && _group is { } g)
        {
            _groupHost.IsVisible = _groupOffered.Count > 0;
            _groupHost.Content = _groupOffered.Count == 0 ? null : W.Row(Txt(T.Get("filter.groupBy"), TextSize.Description, false, Muted).With(t => t.VerticalAlignment = VerticalAlignment.Center),
                GroupChoice(g.On));
        }

        Summarize();
        _reset?.IsEnabled = !AtStart;
    }

    /// <summary>"Status: Installed, Not found    Category: Agents    Group by: Category    Shown: 12 of 40": the values on (a filter with one value is left out).</summary>
    private void Summarize()
    {
        if (_summary == null)
        {
            return;
        }

        var parts = _fields.Where(f => f.Opts.Count > 1).Select(f => (T.Get(f.Label), string.Join(", ", f.Opts.Where(o => !f.Off.Contains(o.Value)).Select(o => o.Label)))).ToList();
        if (_group is { } g && _groupOffered.Count > 0)
        {
            var by = _groupOffered.Where(o => g.On.Contains(o.Value)).Select(o => T.Get(o.Label)).ToList();
            parts.Add((T.Get("filter.groupBy"), by.Count == 0 ? T.Get("filter.groupBy.none") : string.Join(", ", by)));
        }

        parts.Add((T.Get("filter.shown"), _shown == _total ? $"{_total:N0}" : T.Get("filter.shownOf", ("shown", _shown), ("total", _total))));
        // A list wider than half the page runs in a strip of that width (with Animations off it wraps as text).
        var runs = parts.Select(p => Motion.On && _width > 0 && Natural(p.Item2) > _width * LongShare).ToList();
        var split = runs.Contains(true);
        var strips = split ? Strips(parts, runs) : [];
        _parts!.Children.Clear();
        _parts.IsVisible = split;
        _summary.IsVisible = !split;
        var inlines = new InlineCollection();
        for (var i = 0; i < parts.Count; i++)
        {
            var (label, values) = parts[i];
            if (split)
            {
                _parts.Children.Add(Part(label, values, strips[i]));
                continue;
            }

            if (inlines.Count > 0)
            {
                inlines.Add(new Run("    "));
            }

            inlines.Add(new Run(label + ": ") { FontWeight = Emphasis }.With(r => r.Bind(TextElement.ForegroundProperty, _summary.GetResourceObservable(W.Text))));
            inlines.Add(new Run(values));
        }

        _summary.Inlines = inlines;
    }

    private static TextBlock Small(string text) => Txt(text, TextSize.Description, false, Muted);

    private double Natural(string values) => Width(Small(values));

    /// <summary>
    /// The width of each part's running strip (0: the part does not run): half the page, and the room left on the line it lands on, up to the whole list (then it needs no run).
    /// </summary>
    private double[] Strips(List<(string Label, string Values)> parts, List<bool> runs)
    {
        const double Gap = Space.XL;
        var strips = runs.Select(r => r ? _width * LongShare : 0).ToArray();
        // Measured as laid out: the part itself (a running one: its name, and the strip)
        var widths = parts.Select((p, i) => runs[i] ? Width(new DockPanel { Children = { LabelOf(p.Label) } }) + strips[i] : Width(Part(p.Label, p.Values, 0))).ToArray();
        for (int from = 0, to; from < parts.Count; from = to)
        {
            var used = widths[from];
            for (to = from + 1; to < parts.Count && used + Gap + widths[to] <= _width; to++)
            {
                used += Gap + widths[to];
            }

            var running = Enumerable.Range(from, to - from).Where(i => runs[i]).ToList();
            foreach (var i in running)
            {
                var free = Math.Max(0, _width - used - Gap) / running.Count;   // a gap to spare: the parts stay on this line
                strips[i] = Math.Max(strips[i], Math.Min(Natural(parts[i].Values), strips[i] + free));
            }
        }

        return strips;
    }

    /// <summary>The width a control takes in the line. Measured before it is shown, so it gets the line's font (a loose control would measure in the default font).</summary>
    private double Width(Control c)
    {
        TextElement.SetFontFamily(c, TextElement.GetFontFamily(_parts!));
        c.Measure(Avalonia.Size.Infinity);
        return c.DesiredSize.Width;
    }

    private static TextBlock LabelOf(string label)
    {
        var name = Txt(label + ": ", TextSize.Description, false, W.Text).With(t => t.FontWeight = Emphasis);
        DockPanel.SetDock(name, Dock.Left);
        return name;
    }

    private static DockPanel Part(string label, string values, double strip)
    {
        var name = LabelOf(label);
        Control list = strip > 0 ? new Marquee(() => Small(values)) { Width = strip } : Small(values);
        return new DockPanel { Children = { name, list } };
    }

    /// <summary>
    /// The bar for this visit: the search box (taken from its old page) with an optional help button after it, the menus, Group by, the page's own
    /// <paramref name="tools"/> (such as Expand all / Collapse all), Reset last, and the summary line under them.
    /// </summary>
    public Control Build(TextBox search, Control? help = null, Control? tools = null)
    {
        var right = new WrapPanel { ItemSpacing = Space.M, LineSpacing = Space.M, HorizontalAlignment = HorizontalAlignment.Right };
        foreach (var f in _fields)
        {
            f.Menu = new FilterMenu(T.Get(f.Label), () => f.Opts, f.Off, _changed);
            right.Children.Add(f.Menu);
        }

        if (_group != null)
        {
            _groupHost = new ContentControl();
            right.Children.Add(_groupHost);
        }

        if (tools != null)
        {
            right.Children.Add(tools);   // before Reset: Reset always ends the bar, so it is never between two other controls
        }

        _reset = IconBtn("arrow_reset", T.Get("filter.reset"), () =>
        {
            Clear();
            _clearSearch();
            _changed();
        });
        _reset.Resources["ButtonBackgroundDisabled"] = Avalonia.Media.Brushes.Transparent;   // dimmed: a faded icon, no gray fill
        _reset.Resources["ButtonBorderBrushDisabled"] = Avalonia.Media.Brushes.Transparent;
        var reset = _reset;
        reset.PropertyChanged += (_, e) =>
        {
            if (e.Property == InputElement.IsEnabledProperty && reset.Content is Control c)
            {
                c.Opacity = reset.IsEnabled ? 1 : .35;
            }
        };
        right.Children.Add(reset);
        search.MinWidth = Widths.Search;
        Control first = search.Free();
        if (help != null)
        {
            DockPanel.SetDock(help, Dock.Right);
            help.VerticalAlignment = VerticalAlignment.Center;
            help.Margin = new Avalonia.Thickness(Space.M, 0, 0, 0);   // as far from the search as from what follows
            first = new DockPanel { MinWidth = Widths.Search, Children = { help, first } };
        }

        _summary = Txt("", TextSize.Description, false, Muted).With(t => t.TextWrapping = Avalonia.Media.TextWrapping.Wrap);
        _parts = new WrapPanel { ItemSpacing = Space.XL, LineSpacing = Space.XS };
        var lines = new StackPanel { Children = { _parts, _summary } };
        lines.SizeChanged += (_, e) =>
        {
            if (e.WidthChanged)
            {
                _width = e.NewSize.Width;
                Summarize();
            }
        };
        Refresh();
        return new StackPanel
        {
            Spacing = Space.M,
            Children = { new ToolbarPanel { Children = { first, right } }, lines }
        };
    }
}
