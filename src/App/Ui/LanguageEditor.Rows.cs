// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>The rows: where a text is (its id and the note for translators), the English, a box per plural form, and the button that puts it back.</summary>
internal sealed partial class LanguageEditor
{
    private void Fill()
    {
        var own = _own!;
        var q = (_search.Text ?? "").Trim();
        var ids = EnglishTexts.All.Keys.Where(id => _show switch { Changed => own.Changed(id), Missing => own.Missing(id), _ => true }).Where(id => q == "" || Matches(id, q)).ToList();
        _rows.Content = Table.Virtual([new Col(T.Get("language.where"), "1.1*", Min: 160), new Col(T.Get("language.english"), "1.2*", Min: 160), new Col(T.Get("language.yours"), "1.6*", Min: 200), Cols.Action()],
            [.. ids.Select(id => (Func<TableRow>)(() => MakeRow(own, id)))], T.Get("common.noMatch"));
    }

    private bool Matches(string id, string q) =>
        id.Contains(q, StringComparison.OrdinalIgnoreCase) || Has(EnglishTexts.All[id].Text, q) || (_own!.Text(id) is { } mine && Has(mine, q));

    private static bool Has(LanguageText t, string q) => t.Forms.Values.Any(f => f.Contains(q, StringComparison.OrdinalIgnoreCase));

    private TableRow MakeRow(OwnLanguage own, string id)
    {
        var english = EnglishTexts.All[id];
        var where = new StackPanel { Spacing = Space.XXS, Children = { Mono(id).With(t => t.TextWrapping = TextWrapping.Wrap) } };
        if (english.Safety)
        {
            where.Children.Add(Chip(T.Get("language.safety"), WarningMark));
        }

        if (english.Note is { Length: > 0 } note)
        {
            where.Children.Add(Txt(note, TextSize.Description, false, Muted));
        }

        var forms = own.Forms(id);
        var boxes = forms.ToDictionary(f => f, f => Box(own.Text(id)?.Forms.GetValueOrDefault(f) ?? "", english.Text, id, f));
        var problem = Txt("", TextSize.Description, false, WarningKey);
        Button back = null!;
        back = IconBtn("arrow_reset", T.Get("language.reset"), () =>
        {
            own.Reset(id);
            foreach (var (f, box) in boxes)
            {
                box.Text = own.Text(id)?.Forms.GetValueOrDefault(f) ?? "";   // what it says already: typed below does nothing
            }

            Typed();
            Show();
        });
        var mine = new StackPanel { Spacing = Space.XS };
        foreach (var (f, box) in boxes)
        {
            if (forms.Count > 1)
            {
                mine.Children.Add(Txt(FormName(f), TextSize.Description, false, Muted));
            }

            box.PropertyChanged += (_, e) =>
            {
                if (e.Property == TextBox.TextProperty && LanguageFile.Clean(box.Text ?? "") != (own.Text(id)?.Forms.GetValueOrDefault(f) ?? ""))
                {
                    own.Set(id, f, box.Text ?? "");
                    Typed();
                    Show();
                }
            };
            mine.Children.Add(box);
        }

        mine.Children.Add(problem);
        Show();
        return new([where, Txt(string.Join("\n", english.Text.Forms.Values), TextSize.TableCell), mine, back]);

        void Show()
        {
            var why = own.Problem(id);
            problem.Text = why == null ? "" : T.Get("language.problem", ("why", T.Get(why)));
            problem.IsVisible = why != null;
            back.IsVisible = own.Changed(id);
        }
    }

    private static TextBox Box(string text, LanguageText english, string id, string form)
    {
        var box = new TextBox
        {
            Text = text,
            TextWrapping = TextWrapping.Wrap,
            AcceptsReturn = english.Forms.Values.Any(f => f.Contains('\n', StringComparison.Ordinal)),
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
        Avalonia.Automation.AutomationProperties.SetName(box, $"{id} {form}");
        return box;
    }

    private static string FormName(string form) => form switch
    {
        "zero" => T.Get("language.form.zero"),
        "one" => T.Get("language.form.one"),
        "two" => T.Get("language.form.two"),
        "few" => T.Get("language.form.few"),
        "many" => T.Get("language.form.many"),
        _ => T.Get("language.form.other")
    };
}
