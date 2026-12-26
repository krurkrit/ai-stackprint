// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;
using Avalonia.Threading;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// Settings › Language › a language of your own: every text of the app beside its English, changed in place and saved as you type. When it is the language
/// on screen, menu, title bar, tray and widget follow after a moment; this page stays as it is, so the cursor does.
/// </summary>
internal sealed partial class LanguageEditor
{
    private const string All = "all", Changed = "changed", Missing = "missing";
    private static readonly TimeSpan _typing = TimeSpan.FromMilliseconds(700);   // saved this long after the last key

    private readonly Ctx _x;
    private readonly DispatcherTimer _wait = new() { Interval = _typing };
    private OwnLanguage? _own;
    private Control? _page;
    private TextBox _search = null!;
    private ContentControl _rows = null!, _counts = null!, _note = null!;
    private string _show = All;
    private bool _dirty, _shown;   // texts not saved yet; the language on screen changed while typing
    private (int Changed, int Missing) _counted;

    public LanguageEditor(Ctx x)
    {
        _x = x;
        _wait.Tick += (_, _) => Save();
    }

    /// <summary>The page of a language, or null when it is not there or cannot be read. Built once until <see cref="Leave"/>: a rescan does not take the cursor away.</summary>
    public Control? Build(string id)
    {
        if (_page != null && _own?.Id == id)
        {
            return _page;
        }

        Leave();
        _own = OwnLanguages.Mine.Find(id);
        _page = _own == null ? null : Make(_own);
        return _page;
    }

    private ScrollViewer Make(OwnLanguage own)
    {
        _show = All;
        _search = SearchBox(T.Get("language.search"));
        _search.Width = Widths.TitleSearch;
        _search.TextChanged += (_, _) => Fill();
        (_rows, _counts, _note) = (new(), new(), new() { IsVisible = false });
        Count(always: true);
        Fill();
        var head = Head();
        var buttons = Row(Btn(T.Get("common.openFile"), Open, false, "document_edit"), DangerBtn(T.Get("language.remove"), () => Fire.Forget(LanguageSection.RemoveAsync(_x, own.Id, own.Name, Drop)), "delete"));
        DockPanel.SetDock(buttons, Dock.Right);
        head.Children.Add(buttons);
        head.Children.Add(H1(T.Get("settings.page.language"), LanguageSection.Page, own.Name));
        return Page(head, Section("edit", T.Get("language.texts"), new StackPanel
        {
            Spacing = Space.L,
            Children =
            {
                Txt(T.Get("language.texts.about", ("example", "{count}")), TextSize.Description, false, Muted),
                _note,
                new WrapPanel { ItemSpacing = Space.L, LineSpacing = Space.M, Children = { _search, _counts } },
                Txt(T.Get("language.safety.about"), TextSize.Description, false, Muted),
                _rows
            }
        }));
    }

    private void Open()
    {
        Save();
        if (!_dirty && _own != null)
        {
            PathUtil.OpenFile(_own.Path);
        }
    }

    /// <summary>All, Changed and Missing with their counts; drawn again only when a count changed. The rows stay while typing, so a text does not go away under the cursor.</summary>
    private void Count(bool always = false)
    {
        var now = (_own!.ChangedCount, _own.MissingCount);
        if (!always && now == _counted)
        {
            return;
        }

        _counted = now;
        _counts.Content = Segmented(
            [(T.Get("language.all", ("number", EnglishTexts.All.Count.ToString("N0"))), All), (T.Get("language.changed", ("number", now.ChangedCount.ToString("N0"))), Changed), (T.Get("language.missing", ("number", now.MissingCount.ToString("N0"))), Missing)],
            _show, v =>
            {
                _show = v;
                Count(always: true);
                Fill();
            });
    }

    private void Typed()
    {
        _dirty = true;
        Count();
        _wait.Stop();
        _wait.Start();
    }

    /// <summary>Saves what was typed and, when this is the language on screen, shows it. What could not be saved stays typed, with the reason above the texts.</summary>
    public void Save()
    {
        _wait.Stop();
        if (!_dirty || _own == null)
        {
            return;
        }

        try
        {
            OwnLanguages.Save(_own);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Refused(e);
            return;
        }

        _dirty = false;
        _note.IsVisible = false;
        if (_x.S.Settings.Language == LanguageSection.Value(_own.Id))
        {
            _shown = true;
            _x.Relanguage(true);
        }
    }

    private void Refused(Exception e)
    {
        var again = e is FileChangedException
            ? Btn(T.Get("language.readAgain"), () =>
            {
                Drop();
                _x.Refresh();
            }, false, "arrow_sync")
            : Btn(T.Get("common.retry"), Save, false, "arrow_sync");
        _note.Content = Row(Txt(T.Get("language.notSaved", ("error", T.Error(e))), TextSize.Description, false, WarningKey), again);
        _note.IsVisible = true;
    }

    /// <summary>Forgets the page and what was not saved.</summary>
    private void Drop()
    {
        _wait.Stop();
        (_dirty, _own, _page) = (false, null, null);
    }

    public void Leave()
    {
        Save();
        if (_dirty && _own != null)
        {
            Toast.Show(T.Get("language.lost", ("name", _own.Name)), "warning", 8);
        }

        if (_shown)
        {
            _shown = false;
            _x.Host?.RemakeWidget();
        }

        Drop();
    }
}
