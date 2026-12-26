// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>The Keys and sign-in tab: where each app gets its credentials (<see cref="KeysTable"/>), with search and App, How and Now menus.</summary>
internal partial class PermissionsView
{
    private const string Rules = "Rules", Keys = "Keys";
    private string _tab = Rules;
    private string _keyQuery = "";
    private readonly HashSet<string> _offKeyApps = [], _offHows = [], _offNow = [];
    private FilterBar<KeyRow>? _keyBar;
    private ContentControl _keyBody = new();
    private TextBox? _keyBox;
    private List<KeyRow> _keyRows = [];

    /// <summary>The next visit opens on the Keys and sign-in tab.</summary>
    public void ShowKeys() => _tab = Keys;

    private void LeaveKeys()
    {
        _keyBody = new();
        _keyBox = null;
        _keyBar?.Leave();
    }

    private FilterBar<KeyRow> KeyBar()
    {
        if (_keyBar != null)
        {
            return _keyBar;
        }

        _keyBar = new FilterBar<KeyRow>(() => _keyQuery, FillKeys, () =>
        {
            _keyQuery = "";
            _keyBox?.Text = "";
        });
        _keyBar.Add("filter.app", _offKeyApps, r => [r.App], x.AppName, vs => vs.OrderBy(x.AppName, StringComparer.OrdinalIgnoreCase));
        _keyBar.Add("filter.how", _offHows, r => [r.How], KeyScan.HowLabel, vs => KeyScan.Hows.Select(h => h.Id).Where(vs.Contains));
        _keyBar.Add("filter.now", _offNow, r => [r.Now], order: vs => KeyScan.States.Where(vs.Contains));
        return _keyBar;
    }

    private Control KeysPage()
    {
        _keyRows = KeysTable.Read(x);
        _keyBox ??= SearchBox("Search app, variable or file").With(b => b.Text = _keyQuery).OnPause(t =>
        {
            _keyQuery = t.Trim();
            FillKeys();
        });
        var intro = Txt("Where each app gets its credentials. Values are never read, shown or saved; a keychain is named, not opened.", TextSize.Description, false, Muted);
        var bar = KeyBar().Build(_keyBox);
        FillKeys();
        return new StackPanel { Spacing = Space.L, Children = { intro, bar, _keyBody.Free() } };
    }

    private void FillKeys()
    {
        var words = _keyQuery.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var searched = _keyRows.Where(r => words.All(w => KeysTable.Text(x, r).Contains(w, StringComparison.OrdinalIgnoreCase))).ToList();
        var shown = KeyBar().Apply(searched, _keyRows);
        var rows = shown.OrderBy(r => x.AppName(r.App), StringComparer.OrdinalIgnoreCase).Select(r => KeysTable.Row(x, r, true)).ToList();
        var empty = _keyRows.Count == 0 ? "No installed app lists where it keeps credentials." : "Nothing matches. Clear the search or filters.";
        var warn = shown.Count(r => r.Warn);
        var title = $"Keys and sign-in · {ReadableLog.Plural(shown.Select(r => r.App).Distinct().Count(), "app")}" + (warn > 0 ? $" · {warn} to look at" : "");
        _keyBody.Content = Section("key", title, Table.Build(KeysTable.Columns(true), rows, empty));
    }
}
