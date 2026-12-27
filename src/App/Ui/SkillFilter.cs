// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;
using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// The filters of a list of skills, plugins or commands and agents, as a <see cref="FilterBar{T}"/>: App (when the list has several), Level, Project, Type (commands and agents),
/// and for skills Invoked by and From with Group by toggles for both. Shared by the Skills, Plugins and Commands &amp; Agents pages and an app's Skills section.
/// The filters and grouping stay while the app runs.
/// </summary>
internal sealed class SkillFilter
{
    private const string ByInvoked = "invoked", ByFrom = "from";
    private static readonly string[] _invokedValues = ["Agent only", "User only", "Agent and User"];
    private readonly HashSet<string> _offApps = [], _offLevels = [], _offProjects = [], _offInvoked = [], _offFrom = [], _offUpdates = [], _offTags = [], _offUsed = [];   // unchecked values; empty = all
    private readonly HashSet<string> _group = [], _collapsed = [];
    private readonly bool _skill;

    /// <param name="kind">"Skill", "Plugin", "Command" or "Agent".</param>
    /// <param name="appName">An app's name from its id, for an App filter; null: no App filter (the list is one app's).</param>
    /// <param name="search">The search text now.</param>
    /// <param name="changed">Re-runs the list.</param>
    /// <param name="clearSearch">Empties the search box and query (Reset).</param>
    /// <param name="updateStatus">A plugin's update status (Update available, Up to date, Cannot check, Not checked) for an Updates filter; null: none.</param>
    /// <param name="tags">An item's tags (or No tag) for a Tag filter; null: none.</param>
    /// <param name="used">Whether a skill was used in the page's period (Used, Not used, Not known) for a Used filter; null: none.</param>
    /// <param name="onUsage">Whether the Usage tab shows: the Used filter is there only.</param>
    public SkillFilter(string kind, Func<string, string>? appName, Func<string> search, Action changed, Action clearSearch, Func<Item, string>? updateStatus = null, Func<Item, IEnumerable<string>>? tags = null, Func<Item, string>? used = null, Func<bool>? onUsage = null)
    {
        _skill = kind == "Skill";
        Bar = new FilterBar<Item>(search, changed, () =>
        {
            _collapsed.Clear();
            clearSearch();
        });
        if (appName != null)
        {
            Bar.Add("filter.app", _offApps, i => [i.App], appName, vs => vs.OrderBy(appName, StringComparer.OrdinalIgnoreCase));
        }

        Bar.Add("filter.level", _offLevels, i => [i.Level], Levels.Name, vs => Levels.Order.Where(vs.Contains));   // highest priority first
        ProjectField.Add(Bar, _offProjects, i => i.Project);
        if (used != null)
        {
            Bar.Add("filter.used", _offUsed, i => [used(i)], ItemNames.Used, vs => UseCells.UsedOrder.Where(vs.Contains), onUsage);
        }

        if (tags != null)
        {
            Bar.Add("common.tag", _offTags, tags, TagUi.Name, Tags.FilterOrder);
        }

        if (updateStatus != null)
        {
            Bar.Add("filter.updates", _offUpdates, i => [updateStatus(i)], ItemNames.Update, vs => UpdateStatus.All.Append(ItemBrowser.NotChecked).Where(vs.Contains));
        }

        if (_skill)
        {
            Bar.Add("filter.invokedBy", _offInvoked, i => [SkillMatch.Label(i)], ItemNames.Invoked, vs => _invokedValues.Where(vs.Contains));
            Bar.Add("filter.from", _offFrom, i => [SkillMatch.From(i)], ItemNames.From);
            Bar.GroupBy([("filter.invokedBy", ByInvoked), ("filter.from", ByFrom)], _group);
        }
    }

    /// <summary>The tool bar: build it once per visit (<see cref="FilterBar{T}.Build"/>).</summary>
    public FilterBar<Item> Bar { get; }

    /// <summary>The page was left: see <see cref="ItemBrowser.Leave"/>.</summary>
    public void Leave() => Bar.Leave();

    /// <summary>Every filter and the grouping as at first, the headings open (another project or app opened).</summary>
    public void Reset()
    {
        Bar.Clear();
        _collapsed.Clear();
    }

    /// <summary>The items the filters let through, of <paramref name="searched"/> (those the search found, best first); Group by offers a toggle for a field with two values or more.</summary>
    public List<Item> Apply(List<Item> searched, IReadOnlyCollection<Item> all)
    {
        var offered = new List<string>();
        if (_skill && searched.Select(SkillMatch.Label).Distinct().Skip(1).Any())
        {
            offered.Add(ByInvoked);
        }

        if (_skill && searched.Select(SkillMatch.From).Distinct().Skip(1).Any())
        {
            offered.Add(ByFrom);
        }

        return Bar.Apply(searched, all, offered);
    }

    /// <summary>The rows, under collapsible heading rows (name and count) when grouped; headings sorted, items keep their order.</summary>
    public IEnumerable<TableRow> Rows(List<Item> items, Func<Item, TableRow> row, int cols, Action changed) => RowMakers(items, row, cols, changed).Select(m => m());

    /// <summary>The same rows as makers: a row's controls are built when its maker is called (a long list builds only the rows on screen, see <see cref="Table.Virtual"/>).</summary>
    public List<Func<TableRow>> RowMakers(List<Item> items, Func<Item, TableRow> row, int cols, Action changed)
    {
        var res = new List<Func<TableRow>>();
        var on = Bar.Grouping;
        bool byInvoked = on.Contains(ByInvoked), byFrom = on.Contains(ByFrom);
        if (!byInvoked && !byFrom)
        {
            res.AddRange(items.Select(i => (Func<TableRow>)(() => row(i))));
            return res;
        }

        string Key(Item i) => byInvoked && byFrom ? $"{SkillMatch.Label(i)} · {SkillMatch.From(i)}" : byInvoked ? SkillMatch.Label(i) : SkillMatch.From(i);
        string Heading(Item i) => byInvoked && byFrom ? $"{ItemNames.Invoked(SkillMatch.Label(i))} · {ItemNames.From(SkillMatch.From(i))}"
            : byInvoked ? ItemNames.Invoked(SkillMatch.Label(i)) : ItemNames.From(SkillMatch.From(i));
        foreach (var (g, heading) in items.GroupBy(Key).Select(g => (g, Heading: Heading(g.First()))).OrderBy(g => g.Heading, StringComparer.OrdinalIgnoreCase))
        {
            var open = !_collapsed.Contains(g.Key);
            var key = g.Key;
            var count = g.Count();
            res.Add(() =>
            {
                var cells = new Control[cols];
                cells[0] = Row(Motion.Chevron(Icon("chevron_down", IconSize.S).Themed(Avalonia.Controls.Documents.TextElement.ForegroundProperty, Muted), "skills:" + key, open), Title(heading, TextSize.Body), Txt(count.ToString("N0"), TextSize.Description, false, Muted));
                Grid.SetColumnSpan(cells[0], cols);   // the group title runs across the table
                for (var c = 1; c < cols; c++)
                {
                    cells[c] = new Panel();
                }

                return new TableRow(cells, () =>
                {
                    if (!_collapsed.Remove(key)) { _collapsed.Add(key); }
                    Motion.Turn("skills:" + key);
                    changed();
                });
            });
            if (open)
            {
                res.AddRange(g.Select(i => (Func<TableRow>)(() => Motion.Turned("skills:" + key) ? row(i) with { Enter = true } : row(i))));   // its rows fade in as the group opens
            }
        }

        return res;
    }
}
