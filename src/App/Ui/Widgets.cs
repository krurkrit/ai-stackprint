// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;

namespace AiStackprint.Ui;

/// <summary>Small widget factory. Colors are resource keys defined in <see cref="Theme"/>, so light/dark work automatically.</summary>
internal static partial class W
{
    // Resource keys (values in Theme)
    internal const string Background = "Ap.Background", Text = "Ap.Text", Muted = "Ap.Muted", Surface = "Ap.Surface", SideKey = "Ap.Side", MainKey = "Ap.Main", TopKey = "Ap.Top";
    internal const string Subtle = "Ap.Hover", Selected = "Ap.Selected", SelectedSolid = "Ap.SelectedSolid", BorderKey = "Ap.Divider";
    internal const string Accent = "Ap.Accent", OnAccent = "Ap.OnAccent", Link = "Ap.Link";
    internal const string ErrorKey = "Ap.Error", ErrorFill = "Ap.ErrorFill", ErrorHover = "Ap.ErrorHover", ErrorPressed = "Ap.ErrorPressed", OnError = "Ap.OnError", WarningKey = "Ap.Warning", SuccessKey = "Ap.Success";
    internal const string DiffChanged = "Ap.DiffChanged", DiffAdded = "Ap.DiffAdded", DiffRemoved = "Ap.DiffRemoved";
    internal const string ErrorMark = "Ap.ErrorMark", WarningMark = "Ap.WarningMark", SuccessMark = "Ap.SuccessMark";   // status icons, bars and dots (3:1); the keys above are status text (7.1:1)
    internal const string ChartIn = "Ap.ChartIn", ChartOut = "Ap.ChartOut", ChartWrite = "Ap.ChartWrite", ChartRead = "Ap.ChartRead";
    internal const string SuccessText = "Ap.SuccessText", SelectionKey = "Ap.Selection", HighlightKey = "Ap.Highlight", HighlightRingKey = "Ap.HighlightRing", ScrimKey = "Ap.Scrim";
    internal const string ErrorTint = "Ap.ErrorTint";   // behind text past a limit (the part of an instruction file an app does not load)

    private static uint Argb(Color c) => c.ToUInt32();
    /// <summary>WCAG contrast of <paramref name="fg"/> (blended if translucent) on an opaque <paramref name="bg"/>.</summary>
    public static double ContrastRatio(Color fg, Color bg) => Services.Contrast.Ratio(Argb(fg), Argb(bg));
    /// <summary>Whichever of two text colors reads better on <paramref name="bg"/>.</summary>
    public static Color BestText(Color bg, Color a, Color b) => ContrastRatio(a, bg) >= ContrastRatio(b, bg) ? a : b;

    // Appearance (set by Theme.Appearance from Settings). Sizes in code are written for a 14 px base and scaled.
    public static double Scale { get; set; } = 1;
    public static FontWeight Body { get; set; } = FontWeight.Normal;
    public static FontWeight Emphasis { get; set; } = FontWeight.Medium;
    /// <summary>Headings: one step above emphasis, at least SemiBold.</summary>
    public static FontWeight Heading => HeadingWeight ?? (Emphasis >= FontWeight.SemiBold ? FontWeight.Bold : FontWeight.SemiBold);
    public static FontWeight? HeadingWeight { get; set; }
    public static FontFamily? HeadingFont { get; set; }
    /// <summary>Page title and Numbers: weight and family from their font settings (null family: Body's).</summary>
    public static FontWeight PageWeight { get; set; } = FontWeight.Bold;
    public static FontWeight NumbersWeight { get; set; } = FontWeight.Bold;
    public static FontFamily? PageFont { get; set; }
    public static FontFamily? NumbersFont { get; set; }
    /// <summary>The weight and family (null: Body's) of every font setting, by role key; set by <see cref="Theme.Appearance"/>.</summary>
    public static Dictionary<string, (FontWeight Weight, FontFamily? Family)> RoleFonts { get; } = [];

    /// <summary>The weight a text of this step has when it is not bold: Body's, or the weight of the step's own font setting (Description, Table cell, Chart label...).</summary>
    public static FontWeight WeightOf(TextStep step) => step.Role != null && RoleFonts.TryGetValue(step.Role, out var f) ? f.Weight : Body;

    /// <summary>The family of a step's own font setting, or null when it uses Body's.</summary>
    public static FontFamily? FontOf(TextStep step) => step.Role != null && RoleFonts.TryGetValue(step.Role, out var f) ? f.Family : null;

    /// <summary>The typeface for text drawn by hand (chart labels) at a step: its family and weight, or the Emphasis weight when <paramref name="bold"/>.</summary>
    public static Typeface Face(TextStep step, bool bold = false) => new(FontOf(step) ?? Theme.Font, FontStyle.Normal, bold && !OwnsWeight(step) ? Emphasis : WeightOf(step));

    /// <summary>Table header and Badge are bold by their own font setting: the <c>bold</c> flag at a call does not replace its weight.</summary>
    private static bool OwnsWeight(TextStep step) => step.Role == Services.FontRoles.TableHeader || step.Role == Services.FontRoles.Badge;

    /// <summary>Gives a control the size, family and weight of a step (a button or check box whose text is a note).</summary>
    public static T Styled<T>(this T c, TextStep step) where T : TemplatedControl
    {
        c.FontSize = Size(step);
        c.FontWeight = WeightOf(step);
        if (FontOf(step) is { } family)
        {
            c.FontFamily = family;
        }

        return c;
    }
    /// <summary>Emphasis and Side menu may have their own family; a size of their own scales the text (their size over Body's: 1 when they follow it).</summary>
    public static FontFamily? EmphasisFont { get; set; }
    public static FontFamily? MenuFont { get; set; }
    public static double EmphasisScale { get; set; } = 1;
    public static double MenuScale { get; set; } = 1;
    public static FontWeight MenuWeight { get; set; } = FontWeight.Medium;

    /// <summary>Numbers only (digits and separators): aligned digits in the body font.</summary>
    private static void NumberStyle(TextBlock t, string s)
    {
        if (s.Length == 0 || s.Length > 24 || !s.All(c => char.IsDigit(c) || c is ',' or '.' or ' ' or '%' or ':' or '-' or '/')
            || s.IndexOf('-', 1) > 0)   // a date: tabular figures would space its hyphens out; a leading minus is a number
        {
            return;
        }

        t.FontFeatures = FontFeatureCollection.Parse("tnum");
    }
    public static double Size(double px) => Math.Round(px * Scale, 1);
    /// <summary>Chart color of an app category (its slot in <see cref="Theme.Categories"/>); an unknown category is "Other", in muted gray.</summary>
    public static string CategoryKey(string category) => Array.IndexOf(Theme.Categories, category) >= 0 ? "Ap.Cat." + category : Muted;

    /// <summary>
    /// Series colors in a chart: the palette, then generated ones (<see cref="Theme.Slots"/>; with a generator mode no limit,
    /// <see cref="int.MaxValue"/>); past these, series are "Other". Set by <see cref="Theme.Appearance"/>.
    /// </summary>
    public static int ChartSlots { get; set; } = 8;

    /// <summary>Chart color of series <paramref name="slot"/> (1 to <see cref="ChartSlots"/>); past the last slot the muted gray of "Other".</summary>
    public static string ChartKey(int slot) => slot >= 1 && slot <= ChartSlots ? Theme.SlotKey(slot) : Muted;

    /// <summary>
    /// Chart colors by rank: the largest value gets chart color 1, the next color 2, and so on (ties keep their order); past
    /// <see cref="ChartSlots"/>, the muted gray of "Other". The result is in the order of <paramref name="values"/>.
    /// </summary>
    public static string[] RankKeys(IReadOnlyList<double> values)
    {
        var keys = new string[values.Count];
        var rank = 0;
        foreach (var i in Enumerable.Range(0, values.Count).OrderByDescending(i => values[i]).ThenBy(i => i))
        {
            keys[i] = ChartKey(++rank);
        }

        return keys;
    }

    /// <summary>The color of an effort level: the accent, stronger the higher the level; a light gray for none.</summary>
    public static string EffortKey(string? level) => level == null ? "Ap.Effort.None" : $"Ap.Effort.{Math.Min(Services.Effort.Rank(level), Services.Effort.Levels.Count - 1)}";

    /// <summary>A branch in the log graph: Main in muted gray, sub-agent n in chart slot n, past the last slot gray too (each has its name on its chip).</summary>
    public static string AgentKey(int agent) => agent == 0 ? Muted : ChartKey(agent);

    public static T Themed<T>(this T c, AvaloniaProperty p, string key) where T : Control
    {
        c.Bind(p, c.GetResourceObservable(key));
        return c;
    }

    public static T With<T>(this T t, Action<T> a)
    {
        a(t);
        return t;
    }

    /// <summary>Detaches a long-lived control from its old page so a rebuilt page can host it again.</summary>
    public static T Free<T>(this T c) where T : Control
    {
        switch (c.Parent)
        {
            case Panel p:
                p.Children.Remove(c);
                break;
            case ContentControl cc:
                cc.Content = null;
                break;
            case Decorator d:
                d.Child = null;
                break;
        }
        return c;
    }

    /// <summary>Text at a 14-px-based size; bold = the Emphasis weight. It can be selected by dragging and copied, except inside a button or a clickable row (<see cref="CopyableText"/>).</summary>
    public static TextBlock Txt(string s, TextStep? step = null, bool bold = false, string key = Text) => TxtOf(s, step ?? TextSize.Body, bold, key);

    private static TextBlock TxtOf(string s, TextStep size, bool bold, string key) => OwnsWeight(size) ? TxtOwn(s, size, key) : TxtBold(s, size, bold, key);

    private static TextBlock TxtOwn(string s, TextStep size, string key) => TxtBold(s, size, false, key);

    private static TextBlock TxtBold(string s, TextStep size, bool bold, string key) =>
        new CopyableText
        {
            Text = s,
            FontSize = Size(bold ? size * EmphasisScale : size),
            LineHeight = Size(TextSize.Line(bold ? size * EmphasisScale : size)),
            FontWeight = bold ? Emphasis : WeightOf(size),
            TextWrapping = TextWrapping.Wrap
        }.With(t =>
        {
            if (bold && EmphasisFont != null) { t.FontFamily = EmphasisFont; }
            else if (!bold && FontOf(size) is { } own) { t.FontFamily = own; }
            NumberStyle(t, s);
        })
            .Themed(TextBlock.ForegroundProperty, key);

    /// <summary>Like <see cref="Txt"/> but the text can be selected and copied by dragging. Only for text that is not part of a click target.</summary>
    public static SelectableTextBlock Sel(string s, TextStep? step = null, bool bold = false, string key = Text) => SelOf(s, step ?? TextSize.Body, bold, key);

    private static SelectableTextBlock SelOf(string s, TextStep size, bool bold, string key) =>
        OwnsWeight(size) ? SelBold(s, size, false, key) : SelBold(s, size, bold, key);

    private static SelectableTextBlock SelBold(string s, TextStep size, bool bold, string key) =>
        new SelectableTextBlock
        {
            Text = s,
            FontSize = Size(size),
            LineHeight = Size(TextSize.Line(size)),
            FontWeight = bold ? Heading : WeightOf(size),
            TextWrapping = TextWrapping.Wrap
        }
            .With(t =>
            {
                if (bold && HeadingFont != null) { t.FontFamily = HeadingFont; }
                else if (!bold && FontOf(size) is { } own) { t.FontFamily = own; }
            })
            .Themed(TextBlock.ForegroundProperty, key);

    /// <summary>Card titles, names in headers, big numbers: Heading weight.</summary>
    public static TextBlock Title(string s, double? size = null) => Titled(s, size ?? TextSize.Subtitle, Heading, HeadingFont);

    /// <summary>The title at the top of a page: the Page title font setting.</summary>
    public static TextBlock PageTitle(string s) => Titled(s, TextSize.Page, PageWeight, PageFont);

    /// <summary>A big figure on a card: the Numbers font setting.</summary>
    public static TextBlock Figure(string s) => Titled(s, TextSize.Display, NumbersWeight, NumbersFont);

    private static TextBlock Titled(string s, double size, FontWeight weight, FontFamily? font) =>
        new CopyableText
        {
            Text = s,
            FontSize = Size(size),
            LineHeight = Size(TextSize.Line(size)),
            FontWeight = weight,
            TextWrapping = TextWrapping.Wrap,
            VerticalAlignment = VerticalAlignment.Center
        }
            .With(t =>
            {
                if (font != null) { t.FontFamily = font; }
                NumberStyle(t, s);
            });

    /// <summary>A count of zero in the muted color, so the numbers that are there stand out; returns the text block.</summary>
    public static TextBlock Quiet(TextBlock t, string value)
    {
        if (value == "0")
        {
            t.Themed(TextBlock.ForegroundProperty, Muted);
        }

        return t;
    }

    /// <summary>The family of the Path font setting: every path, command and config key uses it (Body's unless changed); logs and code use <see cref="Theme.Mono"/>.</summary>
    public static FontFamily PathFont => FontOf(TextSize.Path) ?? Theme.Font;

    public static TextBlock Mono(string s, TextStep? size = null) => Txt(s, size ?? TextSize.Path).With(t => t.FontFamily = PathFont);   // a path, command or config key

    /// <summary>Set by the main window: navigation for clickable breadcrumb parts.</summary>
    public static Action<string>? GoAction { get; set; }

    /// <summary>Page title. Back/forward live in the window title bar.</summary>
    /// <summary>
    /// The row of a page title with its buttons or filters on the right. It is as tall as a button on every page, so the title sits at the same height whether the page has a button,
    /// a row of pills or nothing at the right.
    /// </summary>
    public static DockPanel Head() => new() { MinHeight = Theme.InputHeight };

    public static Control H1(string s) => PageTitle(s);

    /// <summary>Detail-page title "Parent › Name"; the parent is muted and clickable when <paramref name="go"/> is a view.</summary>
    public static Control H1(string parent, string? go, string name)
    {
        var p = PageTitle(parent).Themed(TextBlock.ForegroundProperty, Muted);
        if (go != null)
        {
            p.Cursor = Hand;
            p.PointerReleased += (_, _) => GoAction?.Invoke(go);
            p.Keys(() => GoAction?.Invoke(go));
        }
        var sep = PageTitle("›").Themed(TextBlock.ForegroundProperty, Muted);
        var last = PageTitle(name);
        last.TextWrapping = Avalonia.Media.TextWrapping.NoWrap;
        last.TextTrimming = Avalonia.Media.TextTrimming.CharacterEllipsis;   // a long name is cut, not the buttons beside it
        ToolTip.SetTip(last, name);
        Grid.SetColumn(sep, 1);
        Grid.SetColumn(last, 2);
        return new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("Auto,Auto,*"),
            ColumnSpacing = Space.L,
            Children = { p, sep, last }
        };
    }
}
