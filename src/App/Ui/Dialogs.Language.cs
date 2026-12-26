// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>What a language file has, before it is added.</summary>
internal static partial class Dialogs
{
    /// <summary>How many texts show, which of them ask before something is sent, changed or deleted (to read first), and which cannot be used. True: add it.</summary>
    internal static Window LanguageReview(LanguageFile file, LanguageReview r)
    {
        Window? w = null;
        var name = file.Name == file.EnglishName ? file.Name : $"{file.Name} · {file.EnglishName}";
        var body = new StackPanel { Spacing = Space.L, Children = { Txt(name, TextSize.Body, true), Txt(T.Get("language.review.texts", ("number", r.Usable), ("total", EnglishTexts.All.Count)), TextSize.Description, false, Muted) } };
        if (r.Unknown > 0)
        {
            body.Children.Add(Txt(T.Get("language.review.unknown", ("count", r.Unknown)), TextSize.Description, false, Muted));
        }

        if (r.Safety.Count > 0)
        {
            Add(T.Get("language.review.safety", ("count", r.Safety.Count)), T.Get("language.review.now"), r.Safety.Select(id => (id, Lines(file.Strings[id]))));
        }

        if (r.Problems.Count > 0)
        {
            Add(T.Get("language.review.problems", ("count", r.Problems.Count)), T.Get("language.review.why"), r.Problems.Select(p => (p.Id, T.Get(p.Why))));
        }

        w = Shell(T.Get("language.review.title"), body, Btn(T.Get("common.cancel"), () => w!.Close(false)).With(b => b.IsCancel = true), Btn(T.Get("common.add"), () => w!.Close(true), true));
        w.Width = OuterWidth(Widths.DialogL);
        return w;

        void Add(string title, string head, IEnumerable<(string Id, string Text)> rows)
        {
            body.Children.Add(Txt(title, TextSize.Body, true));
            body.Children.Add(new ScrollViewer
            {
                MaxHeight = Heights.ViewerS,
                Content = Table.Virtual([new Col(T.Get("language.english"), "1*"), new Col(head, "1*")],
                    [.. rows.Select(x => (Func<TableRow>)(() => new TableRow([Txt(Lines(EnglishTexts.All[x.Id].Text), TextSize.TableCell, false, Muted), Txt(x.Text, TextSize.TableCell)])))])
            });
        }
    }

    private static string Lines(LanguageText t) => string.Join("\n", t.Forms.Values);
}
