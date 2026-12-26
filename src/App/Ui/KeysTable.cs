// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// The Keys and sign-in table (<see cref="KeyScan"/>): how each app signs in, where its credentials are set, and Now. Shown as a tab on the
/// Permissions page and as a card on an app's page. Values are never read into it: a row holds names, places and line numbers only.
/// </summary>
internal static class KeysTable
{
    /// <summary>The rows of the installed apps, read now (a few small files and environment lookups).</summary>
    public static List<KeyRow> Read(Ctx x) =>
        x.Keys().Rows(x.S.Apps.Where(a => a.Installed).Select(a => x.S.Def(a.Id)).OfType<AppDefinition>());

    public static Col[] Columns(bool app) =>
    [
        .. app ? [Cols.App()] : Array.Empty<Col>(),
        new(T.Get("keys.column.how"), "2*", Min: 120),
        new(T.Get("keys.column.where"), "3*", Min: 160),
        Cols.Status() with { Head = T.Get("filter.now") },
        new("", "3*"),
        Cols.Action()
    ];

    public static TableRow Row(Ctx x, KeyRow r, bool app)
    {
        var file = r.Found.FirstOrDefault(f => f.Path != null)?.Path;
        Control action = file != null ? IconBtn("open", T.Get("keys.openFile", ("file", Path.GetFileName(file))), () => PathUtil.OpenFile(file)) : new Panel();
        Control[] cells = [How(r), Where(r), Now(r), Note(r), action];
        return new TableRow(app ? [Txt(x.AppName(r.App), TextSize.Body, true), .. cells] : cells);
    }

    public static string Text(Ctx x, KeyRow r) =>
        $"{x.AppName(r.App)} {r.Label} {KeyNames.How(r.How)} {KeyNames.State(r.Now)} {T.Said(r.Note)} {string.Join(" ", r.Found.Select(f => $"{f.Name} {f.Path} {T.Get(f.Where)}"))}";

    private static string HowIcon(string how) => how switch
    {
        "subscription" => "person",
        "cloud" => "cloud",
        "store" => "lock_closed",
        _ => "key"
    };

    private static Control How(KeyRow r) => Beside(Muted_(Icon(HowIcon(r.How), IconSize.S)), Txt(r.Label, TextSize.Description).With(t => t.TextWrapping = TextWrapping.Wrap));

    /// <summary>Each place: the variable or file name in mono, and under it which kind of place (and the line of a profile or .env file).</summary>
    private static Control Where(KeyRow r)
    {
        if (r.Found.Count == 0)
        {
            return Txt(r.Now == KeyScan.NotRead ? T.Get("keys.notOpened") : T.Get("keys.noneFound"), TextSize.Description, false, Muted);
        }

        var list = new StackPanel { Spacing = Space.XS };
        foreach (var f in r.Found)
        {
            var where = f.Line > 0 ? T.Get("keys.line", ("where", T.Get(f.Where)), ("line", f.Line.ToString(System.Globalization.CultureInfo.InvariantCulture))) : T.Get(f.Where);
            var text = new StackPanel { Children = { Mono(f.Path != null ? ItemBrowser.Breakable(Short(f.Path)) : f.Name), Txt(where, TextSize.Description, false, Muted) } };
            if (f.Path != null)
            {
                ToolTip.SetTip(text, f.Path);
            }

            list.Children.Add(Beside(Muted_(Icon(f.Path != null ? "document" : "code", IconSize.S)), text));
        }

        return list;
    }

    private static Control Now(KeyRow r) => Txt(KeyNames.State(r.Now), TextSize.Badge, true, r.Warn ? WarningKey : r.Now is KeyScan.SignedIn or KeyScan.Set ? SuccessKey : Muted);

    private static Control Note(KeyRow r)
    {
        if (r.Note == null)
        {
            return new Panel();
        }

        var text = Txt(T.Get(r.Note), TextSize.Description, false, r.Warn ? WarningKey : Muted).With(t => t.TextWrapping = TextWrapping.Wrap);
        return r.Warn ? Beside(Icon("warning", IconSize.S).Themed(TextElement.ForegroundProperty, WarningMark), text) : text;
    }

    internal static string Short(string path) =>
        ContextBudget.Inside(path, PathUtil.Home) ? "~" + Path.DirectorySeparatorChar + Path.GetRelativePath(PathUtil.Home, path) : path;

    private static Control Muted_(Control icon) => icon.Themed(TextElement.ForegroundProperty, Muted);
}
