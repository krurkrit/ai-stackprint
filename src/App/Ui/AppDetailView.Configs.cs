// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>The app page's instruction and settings files: a search and Level and Project filters over the table, and the preview of the clicked file.</summary>
internal partial class AppDetailView
{
    private readonly HashSet<string> _offConfigLevels = [], _offConfigProjects = [];
    private FilterBar<Item>? _configBar;
    private Action _configFill = () => { };
    private TextBox? _configSearch;
    private string? _configsApp;   // app the file filters belong to: reset when another app opens
    private string _configQuery = "";

    private FilterBar<Item> ConfigBar()
    {
        if (_configBar != null)
        {
            return _configBar;
        }

        _configBar = new FilterBar<Item>(() => _configQuery, () => _configFill(), () =>
        {
            _configQuery = "";
            _configSearch?.Text = "";
        });
        _configBar.Add("filter.level", _offConfigLevels, i => [i.Level], Levels.Name, vs => Levels.Order.Where(vs.Contains));
        ProjectField.Add(_configBar, _offConfigProjects, i => i.Project);
        return _configBar;
    }

    private Border Configs(AppDefinition d, List<Item> items)
    {
        var bar = ConfigBar();
        if (_configsApp != d.Id)
        {
            _configsApp = d.Id;
            bar.Clear();
            _configQuery = "";
        }

        var cfg = items.Where(i => i.Kind == "Config").OrderBy(i => i.Name, StringComparer.OrdinalIgnoreCase).ThenBy(i => Levels.Rank(i.Level)).ToList();
        var cols = new[] { Cols.Path(), Cols.Level(), Cols.Type(), new Col("Holds", "1.6*"), Cols.Actions() };
        var table = new ContentControl();
        void Fill()   // re-renders only the table, so the tool bar keeps its focus and open menu
        {
            var words = _configQuery.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var searched = cfg.Where(i => words.All(w => $"{i.Name} {i.Description} {i.Path} {LevelLabel(i)}".Contains(w, StringComparison.OrdinalIgnoreCase))).ToList();
            var rows = bar.Apply(searched, cfg).Select(i => new TableRow(
            [
                ItemBrowser.PathCell(i.Path), LevelCell(i), Txt(i.Description, TextSize.TableCell), HoldsCell.For(x, i),
                Row(IconBtn("open", "Open file", () => PathUtil.OpenFile(i.Path)), IconBtn("folder_open", "Open folder", () => PathUtil.OpenFolder(i.Path)), IconBtn("copy", "Copy path", () => Toast.Copy(x.Owner, i.Path)))
            ], () =>
            {
                _preview = _preview == i.Path ? null : i.Path;
                x.Refresh();
            }, _preview == i.Path));
            table.Content = Table.Build(cols, rows, cfg.Count == 0 ? "No instruction or settings files found. Project files show after you add project folders." : "Nothing matches. Clear the search or filters.");
        }

        _configFill = Fill;
        var search = _configSearch = SearchBox("Search file name, path or project").With(b => b.Text = _configQuery).OnPause(q =>
        {
            _configQuery = q.Trim();
            Fill();
        });
        var body = new StackPanel
        {
            Spacing = Space.L,
            Children = { bar.Build(search).With(b => b.IsVisible = cfg.Count > 0), table }
        };
        Fill();
        if (_preview != null && cfg.Any(i => i.Path == _preview))
        {
            body.Children.Add(new ConfigPanel(x, _preview, x.AppName(cfg.First(i => i.Path == _preview).App)));
        }

        return Section("document", "Instructions & settings", body);
    }
}
